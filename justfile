# List available recipes
default:
  @just --list

# The mod runs from inside the clone: out/ is the installed folder, and Steam's
# launch options point straight into it. Move or rename the clone and the launch
# options need updating, which is what `just launch-option` is for.
prefix := justfile_directory() / "out"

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

# Remove the installed folder and build intermediates
clean:
  rm -rf "{{ prefix }}" src/obj src/bin

# --------------------------------- Install ----------------------------------

# Print the line to paste into Steam's launch options for Silksong
launch-option:
  @echo "{{ prefix }}/run.sh %command%"

# What to do in Steam after a first build
setup:
  @echo "Steam > Silksong > Properties > General > Launch Options:"
  @echo "  {{ prefix }}/run.sh %command%"
  @echo
  @echo "Steam > Silksong > Properties > Compatibility:"
  @echo "  the override must be OFF, so the native Linux build runs"
  @echo
  @echo "To uninstall, delete this clone. Clear the launch options too."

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
  # -x and -f follow symlinks, so these also prove the two links resolve.
  check "run.sh is executable"                  '[ -x "{{ prefix }}/run.sh" ]'
  check "libdoorstop.so resolves"               '[ -f "{{ prefix }}/libdoorstop.so" ]'
  check "SilksongHealthBar.dll exists"          '[ -f "{{ prefix }}/SilksongHealthBar.dll" ]'
  check "libdoorstop.so is a 64-bit ELF"        'file -bL "{{ prefix }}/libdoorstop.so" | grep -q "ELF 64-bit"'
  check "Silksong's Managed folder is findable" 'just managed >/dev/null 2>&1'
  echo
  echo "launch options should be:"
  echo "  {{ prefix }}/run.sh %command%"
  exit $status
