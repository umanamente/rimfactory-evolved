// Run with Node and Playwright Chromium. The symbol and rim are white masks:
// in game the rim flashes independently, keeping the pictogram readable.
const { chromium } = require("playwright");
const fs = require("node:fs");
const directory = require("node:path").join(__dirname, "../../Textures");
const paths = {
  Ingredients: "M12 2v12m-5-5 5 5 5-5M3 15v6h18v-6",
  Output: "M2 12h13m-6-6 6 6-6 6M21 4v16",
  Full: "M3 5h10M3 12h10M3 19h10M20 4v9M20 19v.3",
  Skill: "M3 19l9-7 9 7M3 11l9-7 9 7",
  Link: "M3 3l18 18M9 2v5m6-5v5M6 7h12v5M6 12v2a6 6 0 0 0 9 4m-3 1v3",
  Seeds: "M12 21v-9m0 4Q2 16 2 6q10 0 10 10m0-4q0-10 10-10 0 10-10 10",
  Modules: "M4 4l16 16M20 4 4 20M17 12a5 5 0 1 0-10 0a5 5 0 1 0 10 0"
};
const bezel = '<path stroke-linejoin="round" d="M9 2H29q7 0 7 7v19q0 7-7 7H25l-6 7-6-7H9q-7 0-7-7V9q0-7 7-7Z"';
const base = bezel + ' fill="#10171e" stroke="#090d12" stroke-width="4"/>';
const rim = color => bezel + ' fill="none" stroke="'+color+'" stroke-width="2.7"/>';
async function make() {
  fs.mkdirSync(directory, { recursive: true });
  const browser = await chromium.launch({executablePath:process.env.CHROME_PATH});
  try {
    const page = await browser.newPage();
    async function draw(name, body, w=24, h=24) {
      const svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+w+' '+h+'" width="'+w*4+'" height="'+h*4+'">'+body+'</svg>';
      const png = await page.evaluate(async svg => {
        const img = new Image();
        img.src = "data:image/svg+xml;charset=utf-8," + encodeURIComponent(svg);
        await img.decode();
        const canvas = document.createElement("canvas");
        canvas.width = img.width;
        canvas.height = img.height;
        canvas.getContext("2d").drawImage(img,0,0);
        return canvas.toDataURL().split(",")[1];
      },svg);
      fs.writeFileSync(directory + "/" + name + ".png",Buffer.from(png,"base64"));
    }
    for (const [key,path] of Object.entries(paths))
      await draw(key,'<path fill="none" stroke="white" stroke-width="3.1" stroke-linecap="round" stroke-linejoin="round" d="'+path+'"/>');
    await draw("Bench",'<path fill="white" d="M22 4l-5 5-3-3 5-5q-10-2-10 10L2 18a3.1 3.1 0 0 0 4.5 4.3l7-7Q24 15 22 4Z"/><path stroke="white" stroke-width="3" stroke-linecap="round" d="M3 3l3 3m12 12 3 3"/>');
    await draw("Fuel",'<path fill="white" fill-rule="evenodd" d="M11 1c6 4 6 8 6 10l3-3c6 14-8 18-14 13-6-5-1-13-1-13l3 4c3-4 4-8 3-11ZM12 12c-1 3-4 5-3 7a3 3 0 0 0 6 0q0-3-3-7"/>');
    await draw("Bubble",base,38,44);
    await draw("Rim",rim("white"),38,44);
    await draw("Toggle",'<g transform="translate(3 0)">'+base+rim("#ffd04e")+'<path stroke="#ffd04e" stroke-width="4.5" stroke-linecap="round" d="M19 9v11m0 7v.1"/></g>',44,44);
    await draw("Strip",'<rect width="48" height="12" rx="5" fill="#121a20"/><rect x="2" y="2" width="44" height="8" rx="3" fill="white"/>',48,12);
    await draw("Light",'<circle cx="12" cy="12" r="12" fill="#121a20"/><circle cx="12" cy="12" r="9.5" fill="white"/>');
  } finally { await browser.close(); }
}
make().catch(error => { console.error(error); process.exitCode=1; });
