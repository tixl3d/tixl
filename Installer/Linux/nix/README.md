# TiXL on Nix

## Run it on NixOS

```bash
nix run "github:tixl3d/tixl?dir=Installer/Linux/nix"
```

## Run it on another distribution

A Nix-built TiXL cannot reach the host's GPU drivers on its own.
[nixGL](https://github.com/nix-community/nixGL) puts them in front of it:

```bash
# Mesa (Intel, AMD)
nix run --impure github:nix-community/nixGL#nixGLIntel -- \
  nix run "github:tixl3d/tixl?dir=Installer/Linux/nix"

# NVIDIA's proprietary driver
nix run --impure github:nix-community/nixGL#nixGLNvidia -- \
  nix run "github:tixl3d/tixl?dir=Installer/Linux/nix"
```

## Add it to a system or home configuration

```nix
{
  inputs.tixl.url = "github:tixl3d/tixl?dir=Installer/Linux/nix";

  # …

  environment.systemPackages = [ inputs.tixl.packages.x86_64-linux.tixl ];
}
```

## Running an exported Player

Copy the whole export folder. On x86-64 Linux distributions such as Ubuntu 24.04, run the
executable named after the project. The export includes .NET and does not need Nix, but the
[Linux system dependencies](../DEPENDENCIES.md#required) still apply.

On NixOS, install the TiXL package and run `tixl-player` from inside the export folder.
It launches `Player.dll` with the same native libraries as the editor.

## Dependency locking

`deps.json` pins every NuGet package the restore pulls, because the build sandbox has no network.
Regenerate it whenever a `PackageReference` or the .NET SDK version changes:

```bash
nix run .#fetch-deps -- "$PWD/deps.json"
```

## Good to know

- The editor compiles shaders with nixpkgs' `shader-slang`, not the Slang release TiXL pins, so the wrapper
  sets `TIXL_SLANGC_UNPINNED=1` and the startup check logs the version in use instead of asking for the
  pinned one.
