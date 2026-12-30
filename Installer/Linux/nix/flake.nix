{
  description = "TiXL - real-time motion graphics";

  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";

  outputs =
    { self, nixpkgs }:
    let
      # The committed audio library and the Slang build are x86-64 only.
      system = "x86_64-linux";

      pkgs = import nixpkgs { inherit system; };

      lib = pkgs.lib;

      # Read out of Tixl.props, so a release bumps the version in one place. Matched per line, because
      # builtins.match has to match a whole string and the file is more than this one property.
      version = lib.head (
        builtins.match ".*<TixlVersion>([^<]+)</TixlVersion>.*" (
          lib.findFirst (line: lib.hasInfix "<TixlVersion>" line)
            (throw "No <TixlVersion> in Tixl.props - has the property been renamed?")
            (lib.splitString "\n" (builtins.readFile ../../../Tixl.props))
        )
      );

      # SDL3 declares the backends it may load (video, input, audio) in its dlopen notes, which autoPatchelf
      # reads as dependencies. The rest - the audio backends, .NET's ICU and OpenSSL, fonts - is loaded without
      # being declared anywhere, so the whole set also goes on the wrapper's library path.
      runtimeLibraries = [
        pkgs.vulkan-loader
        pkgs.libGL
        pkgs.libdrm
        pkgs.libx11
        pkgs.libxext
        pkgs.libxcursor
        pkgs.libxi
        pkgs.libxrandr
        pkgs.libxfixes
        pkgs.libxscrnsaver
        pkgs.libxtst
        pkgs.libxkbcommon
        pkgs.wayland
        pkgs.libdecor
        pkgs.fribidi
        pkgs.libthai
        pkgs.alsa-lib
        pkgs.libpulseaudio
        pkgs.pipewire
        pkgs.libjack2
        pkgs.udev
        pkgs.dbus
        pkgs.libusb1
        pkgs.stdenv.cc.cc.lib
        pkgs.icu
        pkgs.openssl
        pkgs.fontconfig
        pkgs.freetype
        pkgs.zlib
      ];

      dotnet_sdk = pkgs.dotnetCorePackages.sdk_10_0;

      # The source-built runtime requires a newer glibc ABI than Ubuntu 24.04 provides. Use the
      # binary SDK's pinned Microsoft packs for Player only, before nixpkgs patches their ELF hosts.
      playerPacks =
        let
          packs = pkgs.dotnetCorePackages.sdk_10_0-bin.targetPackages.linux-x64;
          portablePack =
            kind:
            let
              name = "Microsoft.NETCore.App.${kind}.linux-x64";
              pack = lib.findFirst (p: p.pname == name) (throw "Missing ${name}") packs;
            in
            "${pack.overrideAttrs { dontFixup = true; }}/share/nuget/packages/${lib.toLower name}";
        in
        pkgs.linkFarm "tixl-player-packs" {
          "Microsoft.NETCore.App.Ref" = "${dotnet_sdk}/share/dotnet/packs/Microsoft.NETCore.App.Ref";
          "Microsoft.NETCore.App.Host.linux-x64" = portablePack "Host";
          "Microsoft.NETCore.App.Runtime.linux-x64" = portablePack "Runtime";
        };

      # Skia is exported with Operators/Lib. nixpkgs normally patches it inside the NuGet package.
      dotnet = pkgs.dotnetCorePackages.overrideScope (
        _: prev: {
          fetchNupkg =
            args:
            if args.pname == "SkiaSharp.NativeAssets.Linux" then
              (prev.fetchNupkg args).overrideAttrs { dontAutoPatchelf = true; }
            else
              prev.fetchNupkg args;
        }
      );

      # deps.json pins every NuGet package the restore pulls, because the build sandbox has no network.
      # Regenerate it after changing a PackageReference or the SDK version:
      #   nix run .#fetch-deps -- "$PWD/deps.json"
      tixl = dotnet.buildDotnetModule (finalAttrs: {
        pname = "tixl";
        inherit version;

        # The whole repository: the editor's build stages operators, resources and the embedded help.
        src = ../../..;

        dotnet-sdk = dotnet_sdk;
        # The editor compiles operator projects while it runs, so it needs the SDK on PATH, not just a
        # runtime.
        dotnet-runtime = dotnet_sdk;

        nugetDeps = ./deps.json;

        # CompilerSupport.targets looks for the reference pack in the NuGet package root, but nixpkgs' SDK
        # ships it (same version) in its packs folder and deps.json cannot list it, so point the targets there.
        postPatch = ''
          substituteInPlace OperatorCompiler/CompilerSupport.targets \
            --replace-fail "\$([MSBuild]::EnsureTrailingSlash('\$(NuGetPackageRoot)'))microsoft.netcore.app.ref/\$(TixlReferencePackVersion)/" \
                           "${dotnet_sdk}/share/dotnet/packs/Microsoft.NETCore.App.Ref/\$(TixlReferencePackVersion)/"
        '';

        # Restored as a solution, so that deps.json covers every project the build below touches.
        projectFile = "t3.sln";

        # Some NuGet packages the solution references only ship Windows-desktop assets; resolving those on
        # Linux needs the Windows targeting packs.
        dotnetFlags = [ "-p:EnableWindowsTargeting=true" ];

        nativeBuildInputs = [
          pkgs.autoPatchelfHook
          pkgs.file
        ];

        # For autoPatchelf; the same set lands on the wrapper's library path through runtimeDeps.
        buildInputs = runtimeLibraries;
        runtimeDeps = runtimeLibraries;

        # Wrapped by hand in postFixup, to end up with `tixl` rather than the assembly's `TiXL`.
        executables = [ ];

        # What Installer/Linux/build-tarball.sh does, with its restore left out: the build hook has already
        # restored, pinned to linux-x64, while the script's own restore pulls the Windows and macOS runtime
        # packs that Editor.csproj lists as RuntimeIdentifiers - packages nothing here can use.
        #
        # The hook's build phase can't take the place of the explicit solution build either: it passes
        # SelfContained as a global property, which a solution build hands to every project while project
        # references strip it again, so every project would be built twice, in parallel, into the same files.
        buildPhase = ''
          runHook preBuild

          # Exported players run on other machines, so the Player is published self-contained. The editor's
          # build picks it up from this folder.
          dotnet publish Player/Player.csproj \
            --configuration Release \
            --runtime linux-x64 \
            --self-contained \
            -p:NetCoreTargetingPackRoot=${playerPacks} \
            -p:PublishDir="$PWD/Player/bin/ReleasePublished/" \
            ${lib.escapeShellArgs finalAttrs.dotnetFlags}

          # Framework-dependent, as for a distro package: the editor needs the SDK on PATH at runtime anyway.
          dotnet build t3.sln \
            --configuration Release \
            --no-restore \
            ${lib.escapeShellArgs finalAttrs.dotnetFlags}

          # Stages the editor's build output together with the operator packages, resources and embedded help
          # its own MSBuild targets copy there - the layout every Linux package of TiXL shares.
          bash Installer/Linux/build-tarball.sh --skip-build --stage-only --system-slang

          runHook postBuild
        '';

        installPhase = ''
          runHook preInstall

          # Run after autoPatchelf, and only when installing (fetch-deps skips install and fixup).
          stage=Installer/Linux/Output/tixl-linux-x64
          mv "$stage/"{Player,Operators} "$NIX_BUILD_TOP/"
          installExports() {
            mv "$NIX_BUILD_TOP/"{Player,Operators} "$out/lib/tixl/"
            if LC_ALL=C grep -raFl /nix/store/ "$out/lib/tixl/"{Player,Operators}; then
              echo "Export files contain Nix store references" >&2
              exit 1
            fi
          }
          postFixupHooks+=(installExports)

          mkdir -p $out/lib/tixl $out/share
          cp -a "$stage/." $out/lib/tixl/
          cp -a $out/lib/tixl/share/. $out/share/
          # The tarball's dependency notes and installer: Nix brings the SDK, Vulkan and slangc along itself.
          rm -rf $out/lib/tixl/share $out/lib/tixl/install-dependencies.sh $out/lib/tixl/DEPENDENCIES.md

          runHook postInstall
        '';

        # Optional SDL backends nixpkgs doesn't provide or that make no sense here: Steam integration,
        # OpenBSD's sndio, OpenXR, and the obsolete GLES 1 library name.
        autoPatchelfIgnoreMissingDeps = [
          "libsteam_api.so"
          "libsndio.so.7"
          "libopenxr_loader.so.1"
          "libGLES_CM.so.1"
        ];

        postFixup = ''
          wrapDotnetProgram $out/lib/tixl/TiXL $out/bin/tixl

          # On NixOS, bypass the portable apphost's /lib64 interpreter.
          makeWrapperArgs+=(--add-flags "exec ./Player.dll")
          wrapDotnetProgram ${dotnet_sdk}/bin/dotnet $out/bin/tixl-player
        '';

        makeWrapperArgs = [
          # Checked before anything on PATH, so this is the compiler TiXL uses; an explicit TIXL_SLANGC still
          # wins.
          "--set-default TIXL_SLANGC ${pkgs.shader-slang}/bin/slangc"
          # nixpkgs' shader-slang follows Slang's releases, not TiXL's pinned line, and asking for a second
          # compiler next to the packaged one would be worse. The shader cache is keyed on the version in
          # use, so blobs from the two stay apart.
          "--set-default TIXL_SLANGC_UNPINNED 1"
          # /run/opengl-driver/lib holds the system's GPU drivers on NixOS. The separator is an argument of
          # its own: makeWrapper reads --prefix as three words, and the hook splits these strings on spaces.
          "--prefix LD_LIBRARY_PATH : /run/opengl-driver/lib"
          "--set-default DOTNET_CLI_TELEMETRY_OPTOUT 1"
        ];

        meta = {
          description = "Real-time motion graphics and VJ tool";
          homepage = "https://tixl.app";
          license = lib.licenses.mit;
          sourceProvenance = [
            lib.sourceTypes.fromSource
            lib.sourceTypes.binaryNativeCode
          ];
          platforms = [ system ];
          mainProgram = "tixl";
        };
      });
    in
    {
      # `nix run .#fetch-deps -- "$PWD/deps.json"` regenerates deps.json. The script buildDotnetModule
      # exposes is a bare executable in the store, which `nix run` on the package attribute cannot
      # launch, so it is published as an app of its own.
      apps.${system}.fetch-deps = {
        type = "app";
        program = "${tixl.fetch-deps}";
      };

      packages.${system} = {
        inherit tixl;
        default = tixl;
      };
    };
}
