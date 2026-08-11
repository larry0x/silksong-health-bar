{
  description = "Enemy health bars for the native Linux build of Hollow Knight: Silksong";

  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";

  outputs =
    { nixpkgs, ... }:
    let
      # x86_64-linux is the gaming PC, which is the only machine that can
      # actually build this: the compile needs Silksong's own UnityEngine
      # assemblies, and those only exist next to an installed copy of the game.
      # aarch64-darwin is here so the shell at least opens on the Mac, for
      # editing and for `nix flake check`.
      systems = [
        "x86_64-linux"
        "aarch64-darwin"
      ];

      forAllSystems = f: nixpkgs.lib.genAttrs systems (system: f nixpkgs.legacyPackages.${system});
    in
    {
      # No package output. A Nix derivation cannot build this, because the
      # reference assemblies it needs live in the Steam library, outside the
      # store and outside the sandbox. The devShell plus `just build` is the
      # honest way to express that.
      devShells = forAllSystems (pkgs: {
        default = pkgs.mkShell {
          packages = [
            pkgs.dotnet-sdk_9
            pkgs.just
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

          shellHook = ''
            echo "silksong-health-bar: run 'just build', then 'just install'"
          '';
        };
      });
    };
}
