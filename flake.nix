{
  description = "Enemy health bars for the native Linux build of Hollow Knight: Silksong";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";

    # The shared configuration files, justfile recipes, and tools.
    # `just sync-tools` copies the files in at the version flake.lock pins.
    tools = {
      url = "github:larry0x/tools";
      inputs.nixpkgs.follows = "nixpkgs";
    };
  };

  outputs =
    {
      self,
      nixpkgs,
      tools,
    }:
    let
      # x86_64-linux is the gaming PC, which is the only machine that can
      # actually build this: the compile needs Silksong's own UnityEngine
      # assemblies, and those only exist next to an installed copy of the game.
      # aarch64-darwin is here for development, linting, and `nix flake check`.
      systems = [
        "aarch64-darwin"
        "x86_64-linux"
      ];

      forEachSystem = f: nixpkgs.lib.genAttrs systems f;

      # The files this repository takes from the tools repository. This
      # repository has recipes of its own, so the base justfile is base.just,
      # which the justfile imports. `.gitignore` stays repository-local because
      # it also ignores `/out/`, `obj/`, `bin/`, and `health-bar.log`.
      toolsFiles = [
        ".editorconfig"
        ".markdownlint-cli2.yaml"
        ".yamlfmt.yaml"
        ".yamllint.yaml"
        {
          from = "justfile";
          to = "base.just";
        }
      ];
    in
    {
      # Fails while a file taken from the tools repository differs from the
      # pinned version, or a workflow calls the tools repository at another
      # commit.
      checks = forEachSystem (system: {
        tools = tools.lib.check {
          pkgs = nixpkgs.legacyPackages.${system};
          src = self;
          files = toolsFiles;
        };
      });

      # `just sync-tools` runs this, to copy the files in and pin the calls.
      apps = forEachSystem (system: {
        sync-tools = tools.lib.sync {
          pkgs = nixpkgs.legacyPackages.${system};
          files = toolsFiles;
        };
      });

      # No package output. A Nix derivation cannot build this, because the
      # reference assemblies it needs live in the Steam library, outside the
      # store and outside the sandbox. The devShell plus `just build` is the
      # honest way to express that.
      devShells = forEachSystem (
        system:
        let
          pkgs = nixpkgs.legacyPackages.${system};

          # nixpkgs wraps csharpier with `dotnetFromEnv`, which points
          # DOTNET_ROOT at whatever `dotnet` is on PATH (here dotnet-sdk_9).
          # csharpier itself targets a newer .NET runtime bundled in its own
          # wrapper, so run it with DOTNET_ROOT unset and an empty PATH (its
          # wrapper adds coreutils, which, and its own runtime back).
          csharpier = pkgs.writeShellScriptBin "csharpier" ''
            unset DOTNET_ROOT
            PATH="" exec ${pkgs.csharpier}/bin/csharpier "$@"
          '';
        in
        {
          default = pkgs.mkShell {
            packages = tools.lib.packages pkgs ++ [
              csharpier
              pkgs.dotnet-sdk_9
              pkgs.file
            ];

            env = {
              # The SDK looks for its own runtime relative to this. Nix installs
              # the CLI through a wrapper, so point it at the real root.
              DOTNET_ROOT = "${pkgs.dotnet-sdk_9}/share/dotnet";

              # Nothing here should phone home, and the banner is noise in a
              # shell that exists to run one command.
              DOTNET_CLI_TELEMETRY_OPTOUT = "1";
              DOTNET_NOLOGO = "1";
              DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1";
            };
          };
        }
      );
    };
}
