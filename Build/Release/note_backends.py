"""Talks to the language models for player_notes.py. All providers offer the same three steps, so the scenario does not change.

    chat = backend.chat(model, system, schema, tools, files, task)
    calls, answer = chat.next()      either tool calls [(id, name, values)] or the finished JSON
    chat.reply(results) or chat.say(text)
"""
import itertools
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time

import note_status

TIMEOUT = 300  # Seconds for one request. Free services sometimes stop answering.
PAUSES = 30, 60, 120, 240, 300  # Seconds. Many people share the free models, so they are often busy. The last pause repeats.
PATIENCE = 450  # Seconds to wait for a busy model while another one can step in or a release waits.
PLAN_TIMEOUT = 900  # Claude Code repeats failed requests itself, so one run can take longer.


class Meter:
    """Counts dollars and requests of one profile."""

    def __init__(self, prices, max_cost, max_requests=60):
        self.prices, self.max_cost, self.max_requests = prices, max_cost, max_requests
        self.cost, self.requests, self.started = 0.0, 0, time.monotonic()

    def start(self):
        if self.requests >= self.max_requests or (self.max_cost and self.cost >= self.max_cost):
            raise RuntimeError(f"Stopped at the limit: ${self.cost:.2f}, {self.requests} requests")
        self.requests += 1
        self.started = time.monotonic()

    def add(self, model, **tokens):
        price = self.prices.get(model, {})  # A model without a price is free.
        self.cost += sum((count or 0) * price.get(kind, 0) for kind, count in tokens.items()) / 1e6
        used = ", ".join(f"{kind} {count}" for kind, count in tokens.items() if count)
        print(f"{model}: {time.monotonic() - self.started:.0f} s, {used}", file=sys.stderr)


class Claude:
    def __init__(self, key, meter, url=None):
        import anthropic  # The build itself does not need the packages of the providers.
        self.client = anthropic.Anthropic(api_key=key, base_url=url, timeout=TIMEOUT)
        self.errors, self.meter = (anthropic.APIError,), meter

    def estimate(self, model, system, text):
        """The price of reading the text once. Counting is free."""
        count = self.client.messages.count_tokens(model=model, system=system, messages=[{"role": "user", "content": text}])
        return count.input_tokens * self.meter.prices[model]["cache_write"] / 1e6

    def chat(self, *args):
        return ClaudeChat(self, *args)


class ClaudeChat:
    def __init__(self, backend, model, system, schema, tools, files, task):
        self.backend, self.model = backend, model
        # The files come first and stay the same, so the next chat reads them from the cache at a twentieth of the price.
        content = [{"type": "text", "text": files, "cache_control": {"type": "ephemeral"}}, {"type": "text", "text": task}]
        self.messages = [{"role": "user", "content": content}]
        self.request = {"model": model, "max_tokens": 32000, "system": system, "cache_control": {"type": "ephemeral"},
                        "output_config": {"format": {"type": "json_schema", "schema": schema}}}
        if tools:
            self.request["tools"] = [{"name": n, "description": d, "input_schema": s} for n, d, s in tools]
        if "haiku" not in model:  # The small model has no server fallback.
            self.request["output_config"]["effort"] = "high"
            self.request |= {"betas": ["server-side-fallback-2026-07-01"], "fallbacks": "default"}

    def next(self):
        self.backend.meter.start()
        with self.backend.client.beta.messages.stream(messages=self.messages, **self.request) as stream:
            answer = stream.get_final_message()
        usage = answer.usage
        self.backend.meter.add(self.model, input=usage.input_tokens, output=usage.output_tokens,
                               cache_write=usage.cache_creation_input_tokens, cache_read=usage.cache_read_input_tokens)
        self.messages.append({"role": "assistant", "content": answer.content})
        if answer.stop_reason == "tool_use":
            return [(b.id, b.name, b.input) for b in answer.content if b.type == "tool_use"], None
        if answer.stop_reason != "end_turn":
            raise RuntimeError(f"No usable answer: {answer.stop_reason}")
        return [], json.loads(next(b.text for b in reversed(answer.content) if b.type == "text"))

    def reply(self, results):
        self.messages.append({"role": "user", "content": [
            {"type": "tool_result", "tool_use_id": i, "content": text, "is_error": failed} for i, text, failed in results]})

    def say(self, text):
        self.messages.append({"role": "user", "content": text})


class OpenAiStyle:
    """Gemini, OpenRouter, a local Ollama and other services with the older chat format of OpenAI. Only the address differs."""

    effort = None  # How much the model thinks. Without it the service decides.
    retries = 0  # The chat repeats failed requests itself. More of them would only use up the few requests of a day.
    name, patience = "The model", PATIENCE

    def __init__(self, key, meter, url=None):
        import openai
        self.client = openai.OpenAI(api_key=key, base_url=url, timeout=TIMEOUT, max_retries=self.retries)
        self.errors, self.meter = (openai.OpenAIError,), meter
        # OpenRouter answers 429 when a model is busy, Gemini 503.
        self.busy, self.silent = (openai.RateLimitError, openai.InternalServerError), openai.APIConnectionError

    def estimate(self, model, system, text):
        return len(system + text) / 3 * self.meter.prices.get(model, {}).get("input", 0) / 1e6

    def chat(self, *args):
        return OpenAiChat(self, *args)


class OpenAiChat:
    def __init__(self, backend, model, system, schema, tools, files, task):
        self.backend, self.model = backend, model
        self.messages = [{"role": "system", "content": system}, {"role": "user", "content": f"{files}\n\n{task}"}]
        self.request = {"model": model, "response_format": {
            "type": "json_schema", "json_schema": {"name": "answer", "strict": True, "schema": schema}}}
        if backend.effort:
            self.request["reasoning_effort"] = backend.effort
        if tools:
            self.request["tools"] = [{"type": "function", "function": {"name": n, "description": d, "parameters": s}} for n, d, s in tools]

    def next(self):
        self.backend.meter.start()
        answer = self.ask()
        choice, usage = answer.choices[0], answer.usage
        self.backend.meter.add(self.model, input=usage.prompt_tokens, output=usage.completion_tokens)
        # The whole message goes back, because some services add fields that they need in the next request.
        self.messages.append(choice.message.model_dump(exclude_none=True))
        if choice.message.tool_calls:
            return [(c.id, c.function.name, json.loads(c.function.arguments)) for c in choice.message.tool_calls], None
        if choice.finish_reason != "stop" or not choice.message.content:
            raise RuntimeError(f"No usable answer: {choice.finish_reason}")
        return [], json.loads(choice.message.content)

    def reply(self, results):
        self.messages += [{"role": "tool", "tool_call_id": i, "content": text} for i, text, _ in results]

    def ask(self):
        end = None
        for number in itertools.count():
            try:
                return self.backend.client.chat.completions.create(messages=self.messages, **self.request)
            except (*self.backend.busy, self.backend.silent) as error:
                end = end or time.monotonic() + self.backend.patience
                left = round(end - time.monotonic())
                if left <= 0 or re.search("(?i)per.?day", str(error)):
                    raise
                reason = "does not answer" if isinstance(error, self.backend.silent) else "is busy"
            pause = min(PAUSES[min(number, len(PAUSES) - 1)], left)
            note_status.wait(self.backend.name, reason, pause, left - pause)

    def say(self, text):
        self.messages.append({"role": "user", "content": text})


class OpenAi(OpenAiStyle):
    """OpenAI itself. Its newer models use tools only in the Responses API, which the other services do not have."""

    retries = 3

    def chat(self, *args):
        return OpenAiResponse(self, *args)


class OpenAiResponse:
    def __init__(self, backend, model, system, schema, tools, files, task):
        self.backend, self.model = backend, model
        # The mark behind the files lets the next chat read them from the cache at a twentieth of the price.
        content = [{"type": "input_text", "text": files, "prompt_cache_breakpoint": {"mode": "explicit"}}, {"type": "input_text", "text": task}]
        self.messages = [{"role": "user", "content": content}]
        self.request = {"model": model, "instructions": system, "max_output_tokens": 32000, "reasoning": {"effort": "high"},
                        "store": False, "include": ["reasoning.encrypted_content"],  # OpenAI keeps nothing, so its thoughts are sent back too.
                        "text": {"format": {"type": "json_schema", "name": "answer", "strict": True, "schema": schema}}}
        if tools:
            self.request["tools"] = [{"type": "function", "name": n, "description": d, "parameters": s, "strict": True} for n, d, s in tools]

    def next(self):
        self.backend.meter.start()
        answer = None
        with self.backend.client.responses.create(input=self.messages, stream=True, **self.request) as stream:
            for event in stream:
                if event.type == "error":
                    raise RuntimeError(f"No usable answer: {event.message}")
                answer = getattr(event, "response", answer)  # The last event holds the whole answer.
        if not answer or not answer.usage:
            raise RuntimeError(f"No usable answer: {answer.error.message if answer and answer.error else 'the connection ended'}")
        usage, details = answer.usage, answer.usage.input_tokens_details
        written = getattr(details, "cache_write_tokens", None) or 0
        self.backend.meter.add(self.model, input=usage.input_tokens - details.cached_tokens - written, output=usage.output_tokens,
                               cache_write=written, cache_read=details.cached_tokens)
        if answer.status != "completed":
            raise RuntimeError(f"No usable answer: {answer.incomplete_details.reason if answer.incomplete_details else answer.status}")
        self.messages += [item.model_dump(exclude_none=True) for item in answer.output]
        if calls := [(i.call_id, i.name, json.loads(i.arguments)) for i in answer.output if i.type == "function_call"]:
            return calls, None
        if not answer.output_text:
            raise RuntimeError("No usable answer: the model refused")
        return [], json.loads(answer.output_text)

    def reply(self, results):
        self.messages += [{"type": "function_call_output", "call_id": i, "output": text} for i, text, _ in results]

    def say(self, text):
        self.messages.append({"role": "user", "content": text})


class ClaudeCode:
    """Runs the Claude Code program, which uses the limits of a Claude subscription instead of paid API requests.

    The token comes from "claude setup-token". The program gets no tools, settings or access to the repository: when the
    model wants to see a file, it says so in its answer, and the scenario reads the file as for every other provider.
    """

    def __init__(self, token, meter, url=None):
        self.errors, self.meter = (OSError, subprocess.SubprocessError), meter
        self.read = {}  # Conversations that hold only the files, to start the next ones from.
        # An API key would win over the token, and the requests would be paid.
        self.env = {k: v for k, v in os.environ.items() if k not in ("ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN")}
        if token:
            self.env["CLAUDE_CODE_OAUTH_TOKEN"] = token

    def estimate(self, model, system, text):
        return 0.0

    def chat(self, *args):
        return ClaudeCodeChat(self, *args)

    def run(self, options, text):
        program = shutil.which("claude")
        if not program:
            raise RuntimeError("Claude Code is not installed")
        done = subprocess.run([program, "-p", "--output-format", "json", "--safe-mode", "--strict-mcp-config", "--tools", "", *options],
                              input=text, capture_output=True, encoding="utf-8", cwd=tempfile.gettempdir(), env=self.env, timeout=PLAN_TIMEOUT)
        if not done.stdout.strip():
            raise RuntimeError(f"Claude Code stopped with code {done.returncode}: {done.stderr.strip()[-300:]}")
        return json.loads(done.stdout)


class ClaudeCodeChat:
    def __init__(self, backend, model, system, schema, tools, files, task):
        self.backend, self.model, self.with_tools, self.session = backend, model, bool(tools), None
        self.files, self.text, self.system = files, task, system
        if tools:
            listed = "\n".join(f"- {name}({next(iter(s['properties']))}): {about}" for name, about, s in tools)
            system += ("\n\nTools: you cannot call them directly. To use them, put the calls into \"open\" and set \"answer\" to null. "
                       "You get the results in the next message. When you need nothing more, leave \"open\" empty and fill \"answer\".\n" + listed)
            self.fields = {name: next(iter(s["properties"])) for name, _, s in tools}
            call = {"type": "object", "properties": {"tool": {"type": "string", "enum": list(self.fields)}, "value": {"type": "string"}},
                    "required": ["tool", "value"], "additionalProperties": False}
            schema = {"type": "object", "properties": {"open": {"type": "array", "items": call}, "answer": {"anyOf": [schema, {"type": "null"}]}},
                      "required": ["open", "answer"], "additionalProperties": False}
        self.options = ["--model", model, "--system-prompt", system, "--json-schema", json.dumps(schema)]
        if "haiku" not in model:
            self.options += ["--effort", "high"]

    def next(self):
        self.backend.meter.start()
        if self.session:
            return self.unpack(self.send(["--resume", self.session], self.text))
        if not self.with_tools:
            return self.unpack(self.send([], f"{self.files}\n\n{self.text}"))
        # The first draft and the review need the same files. They are sent once, and both conversations continue from there,
        # because reading them again from the cache uses the limits much less.
        start = (self.model, self.system, self.files)
        if start not in self.backend.read:
            self.send([], f"{self.files}\n\nThis message only holds the files. The task follows. Answer now with an empty \"open\" and a null \"answer\".")
            self.backend.read[start] = self.session
            self.backend.meter.start()
        return self.unpack(self.send(["--resume", self.backend.read[start], "--fork-session"], self.text))

    def send(self, options, text):
        result = self.backend.run(self.options + options, text)
        usage = result.get("usage", {})
        self.backend.meter.add(self.model, input=usage.get("input_tokens"), output=usage.get("output_tokens"),
                               cache_write=usage.get("cache_creation_input_tokens"), cache_read=usage.get("cache_read_input_tokens"))
        # A used up limit also ends here, and the next profile takes over.
        if result.get("is_error") or not result.get("structured_output"):
            raise RuntimeError(f"No usable answer: {result.get('result') or result.get('subtype')}")
        self.session = result["session_id"]
        return result["structured_output"]

    def unpack(self, answer):
        if not self.with_tools:
            return [], answer
        if answer["answer"]:
            return [], answer["answer"]
        if not answer["open"]:
            raise RuntimeError("No usable answer: neither notes nor files to open")
        return [(f"{i}", c["tool"], {self.fields[c["tool"]]: c["value"]}) for i, c in enumerate(answer["open"], 1)], None

    def reply(self, results):
        self.text = "\n\n".join(f"# Result {i}{' (failed)' if failed else ''}\n{text}" for i, text, failed in results)

    def say(self, text):
        self.text = text


def summary(text):
    """Adds a line to the page of the run on GitHub."""
    if path := os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(path, "a", encoding="utf-8") as page:
            page.write(text + "\n")


KINDS = {"claude": Claude, "subscription": ClaudeCode, "openai": OpenAi}


def order(settings, use):
    """The profiles that --use names, the first one first. A profile that is no mode has nobody who steps in."""
    use = use or settings["use"]
    names = settings["modes"].get(use, [use])
    if names[0] not in settings["profiles"]:
        sys.exit("Only drafts can be written by all models. Choose one." if use == "all" else f"note_writers.json has no mode or profile {use}")
    return names


def connect(settings, name, keys, prices):
    """Opens the provider of a profile. Returns None when its key is not set."""
    profile = settings["profiles"][name]
    provider = settings["providers"][profile["provider"]]
    key = keys.get(provider["key"], "").strip("\ufeff \r\n\t")  # PowerShell may put a byte order mark before a secret.
    if not key:
        return None
    kind = KINDS.get(profile["provider"], OpenAiStyle)
    # Without a cost limit nothing is paid, also when the same model has a price in the API.
    backend = kind(key, Meter(prices if profile["max_cost"] else {}, profile["max_cost"]), provider.get("url"))
    backend.name = profile["name"]
    if "effort" in provider:
        backend.effort = provider["effort"]
    return backend
