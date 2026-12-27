# How a reviewed change reaches the Steam Workshop

<!-- summary: We use commit titles to choose a version, keep the release decision with the owner and send the same package to GitHub and Steam. -->

We wanted to prepare several changes together. A new conveyor feature might be ready while its placement instructions still needed a correction. Once the Workshop item was public, sending every completed change straight to subscribers would have left very little time to check the combination.

We gave the two long-lived branches different jobs. Individual changes go through review into `develop`. The release pull request collects what is ready for `main` and stays in draft until the owner decides to publish. While it waits, we can check the proposed notes, the website build and the game scenarios affected by the changes.

When a small pull request is squashed, its title becomes the commit title. We use that title to describe what changed and to select the version. The release calculation reads the commits since the last tag and takes the largest applicable increase.

<!-- decision-widget: choices -->

**Documentation · Keep 1.4.2**

A change confined to the documentation leaves the Workshop package alone.

**Repair · Prepare 1.4.3**

A fix, performance change or revert calls for a patch release.

**Feature and repair · Prepare 1.5.0**

A feature raises the minor version once, even with several repairs in the same release.

**Breaking change · Prepare 2.0.0**

A breaking change takes precedence over the other titles.

*Each example starts at version 1.4.2.*

<!-- /decision-widget -->

We keep the individual titles when the release reaches `main` by using a merge commit for that pull request. Squashing the whole release would leave the version calculation with a single title.

The source carries 0.0.0. The release build writes the selected number into the assembly, About.xml and Manifest.xml. After the checks pass, the workflow tags the version and attaches the package to its GitHub release. The Steam step downloads that archive and checks the version inside it against the tag before sending the files and change note.

That also gives us a way to retry an interrupted upload from the original package. The Workshop description, artwork and visibility stay as the owner set them. Tests that need a running colony still have to be completed before release.
