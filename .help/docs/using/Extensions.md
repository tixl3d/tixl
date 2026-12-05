# Extensions

Some operators and examples don't come with the default install of TiXL: Ableton Link, NDI, the MediaPipe tracking
operators and the Community Examples. Others are published by the community, such as example collections and the
projects behind demoscene productions. All of them are extensions you install when you need them, from
**Settings → Extensions**. This page explains why, how to install and remove them, and what happens to projects that
use them.

## Why some operators are extensions

TiXL itself is free software under the MIT licence, and everything in the default install can be shipped under
licences compatible with it. A few integrations can't:

- **Ableton Link** is licensed under the GPL.
- **NDI** depends on NDI's own proprietary runtime and SDK licence.
- **MediaPipe** is large (about 100 MB, mostly trained models) and only works on Windows so far.
- **Community Examples** are examples made by TiXL users. Not everybody needs them, and they would make every
  installer larger.

Keeping them out of the default install means TiXL can be packaged for Linux distributions and app stores, and
everybody downloads only what they use.

## Installing an extension

1. Open **Settings** and select **Extensions**.
2. Tick the extensions you want. Each row shows its licence and download size.
3. Click **Install & Restart**.

TiXL downloads the extensions, checks them, and restarts. After the restart their operators show up in the symbol
library like any other operator.

An extension that isn't available on your platform yet is shown greyed out, for example *Not available on Linux
yet*.

Extensions released with TiXL are built for one TiXL version. Each TiXL version keeps its own extensions, and after an
update you install them again from the same page.

## Community extensions

Below the extensions released with TiXL, the page lists extensions published by the community. They come from a
reviewed registry at [github.com/tixl3d/extensions](https://github.com/tixl3d/extensions), which the page links to,
and are marked as *not maintained by the TiXL team*.

Community extensions are projects, not builds: TiXL compiles them when they are installed and again after a TiXL
update, so they keep working with newer versions. Each row shows the version, the licence and the download size; when
a newer version is listed, the row says *update available*, and ticking it again installs the update.

TiXL looks for extensions only when you open **Settings → Extensions**. The list is cached, so without internet access
the page shows the last list it loaded.

To publish a project of your own, export it with **Share Project**, upload the file as a release of your repository and
add an entry to the registry with a pull request. The registry's
[README](https://github.com/tixl3d/extensions#readme) explains the details.

Share Project helps with each release: raise the version with **Patch**, **Minor** or **Major** before exporting. After
the export it lists the command that creates the GitHub release, and, once **Settings → Extensions → Publishing** points
to your clone of the registry, adds the new version with its size, SHA-256 and download address to `registry.json`.

## Removing an extension

Untick it and click **Install & Restart**. Projects that use its operators keep them (see below).

## Projects that use an extension

When you open a project that uses operators of an extension you haven't installed, TiXL doesn't delete them. They
show up as missing operators in the graph, and their settings and connections stay in the project files when you
save. As soon as you install the extension, they work again.

Some examples use these operators too, for example the VJ setups in *Examples by pixtur* use [AbletonLinkSync].
Without the extension those parts of the examples stay empty.

## Declaring what your project needs

If your project uses operators from other projects or extensions, for example scenes from *Demos by Still and WAKE*
or helpers from *Examples by pixtur*, declare them: right-click the project in the project list and choose
**Properties...**.

- **Dependencies** lists what you declared, with the lowest version your project works with. A checkmark means it is
  loaded; a warning means it is missing or older than required.
- Projects and extensions your operators use but you haven't declared are listed under *Used but not declared*, with a
  **+** button. **Add...** declares any other loaded project or extension. Everything that ships with TiXL is always
  available and never needs declaring.
- The same dialog edits the title (also shown in the project list), description, licence and extension id that
  **Share Project** and the extension list show. Set the extension id (`<owner>.<Name>`) once before sharing: other
  projects refer to yours by it.

A declaration doesn't change which operators your project can use. It tells TiXL what to check: when you open the
project, missing or outdated dependencies are logged and shown under the project's name in the list. **Share Project**
writes them into the package, and only allows operators from another of your projects when it is declared.

## Installing from a file

Without internet access, or to try an extension that was built locally, use **Install from File...** on the same
page and pick a `.nupkg` file. This also works for a project exported with **Share Project**. The extension is
installed at the next restart. Installed extensions are read-only: copy a project into your own projects to change it.

## Extensions you already have as a project

If a project in your project folders is the same package as a listed extension (for example because you work on it),
its row can't be ticked and says *Loaded from your projects*. A second copy wouldn't be used.

## Where extensions are stored

Installed extensions live in the `Extensions` folder of your TiXL settings folder (the folder icon below the
categories in Settings opens it). Each one has its own subfolder. You don't need to touch them; install and remove extensions from the
settings page, so TiXL can apply the changes when it starts.

## See also

- [Backups](Backups.md)
- [Exporting executables](ExportExecutables.md)
