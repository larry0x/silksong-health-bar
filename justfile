# List available recipes
default:
  @just --list

# Where the mod is installed. Steam's launch options point at this path.
prefix := env_var('HOME') / "silksong-health-bar"

# ---------------------------------- Build -----------------------------------

# Compile the mod and assemble out/
build:
  #!/usr/bin/env bash
  set -euo pipefail
  managed="$(just managed)"
  echo "using $managed"
  dotnet build src/SilksongHealthBar.csproj -c Release -p:SilksongManaged="$managed"

# Print the path to Silksong's Managed folder, or fail saying where it looked
managed:
  #!/usr/bin/env bash
  set -euo pipefail

  # An explicit override wins, for an install this recipe cannot guess.
  if [ -n "${SILKSONG_MANAGED:-}" ]; then
    echo "$SILKSONG_MANAGED"
    exit 0
  fi

  # Steam keeps its libraries in libraryfolders.vdf, one "path" line each. The
  # game does not have to live in the default library, so read the file rather
  # than assuming.
  roots=("$HOME/.local/share/Steam" "$HOME/.steam/steam" "$HOME/.steam/root")
  for base in "${roots[@]}"; do
    vdf="$base/steamapps/libraryfolders.vdf"
    [ -f "$vdf" ] || continue
    while read -r extra; do
      [ -n "$extra" ] && roots+=("$extra")
    done < <(sed -n 's/.*"path"[[:space:]]*"\(.*\)".*/\1/p' "$vdf")
  done

  for base in "${roots[@]}"; do
    for managed in "$base"/steamapps/common/"Hollow Knight Silksong"/*_Data/Managed; do
      if [ -f "$managed/UnityEngine.CoreModule.dll" ]; then
        echo "$managed"
        exit 0
      fi
    done
  done

  echo "Could not find Silksong's Managed folder. Looked under:" >&2
  printf '  %s\n' "${roots[@]}" >&2
  echo "Set SILKSONG_MANAGED to the '..._Data/Managed' path and try again." >&2
  exit 1

# Remove build outputs
clean:
  rm -rf out build src/obj src/bin

# --------------------------------- Install ----------------------------------

# Build, then replace ~/silksong-health-bar with the result
install: build
  #!/usr/bin/env bash
  set -euo pipefail
  # Replace rather than merge, so a file dropped from a later version cannot
  # linger. The only thing lost is the log, which is per-launch anyway.
  rm -rf "{{ prefix }}"
  cp -r out "{{ prefix }}"
  echo "installed to {{ prefix }}"
  echo
  echo "Steam > Silksong > Properties > General > Launch Options:"
  echo "  {{ prefix }}/run.sh %command%"
  echo
  echo "Steam > Silksong > Properties > Compatibility:"
  echo "  the override must be OFF, so the native Linux build runs"

# Remove ~/silksong-health-bar (also clear the Steam launch options by hand)
uninstall:
  rm -rf "{{ prefix }}"
  @echo "removed {{ prefix }}; now clear Silksong's launch options in Steam"

# ------------------------------- Diagnostics --------------------------------

# Follow the log the launcher and the mod write
log:
  tail -f "{{ prefix }}/health-bar.log"

# Show the log from the most recent launch
last-log:
  @cat "{{ prefix }}/health-bar.log"

# Check that an install looks right
doctor:
  #!/usr/bin/env bash
  set -uo pipefail
  status=0
  check() {
    if eval "$2"; then echo "ok       $1"; else echo "MISSING  $1"; status=1; fi
  }
  check "{{ prefix }}/run.sh is executable"        '[ -x "{{ prefix }}/run.sh" ]'
  check "{{ prefix }}/libdoorstop.so exists"       '[ -f "{{ prefix }}/libdoorstop.so" ]'
  check "{{ prefix }}/SilksongHealthBar.dll exists" '[ -f "{{ prefix }}/SilksongHealthBar.dll" ]'
  check "libdoorstop.so is a 64-bit ELF"           'file -b "{{ prefix }}/libdoorstop.so" | grep -q "ELF 64-bit"'
  check "Silksong's Managed folder is findable"    'just managed >/dev/null 2>&1'
  exit $status
