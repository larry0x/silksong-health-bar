#!/bin/sh
#
# Silksong health bar -- launcher.
#
# Put this in Steam's launch options for Hollow Knight: Silksong, absolute path,
# with %command% after it:
#
#     /home/<user>/silksong-health-bar/run.sh %command%
#
# What it does: preloads Unity Doorstop into the game process and points it at
# SilksongHealthBar.dll. Doorstop hooks the Mono runtime as it starts and calls
# Doorstop.Entrypoint.Start() in that assembly, before any game code runs.
#
# Linux x86_64 and the native Silksong build only. Under Proton the game is a
# Windows binary and none of this applies.
#
# The Steam argument rotation below is taken from Unity Doorstop's own
# assets/nix/run.sh (NeighTools/UnityDoorstop, LGPL-2.1). Everything else in
# that script -- macOS, x86, debugger and CoreCLR options, argument parsing --
# is dropped, because this launcher serves exactly one game on one platform.

set -e

# Our own directory, resolved without readlink -f (not POSIX).
self="/$0"
self=${self%/*}
self=${self#/}
self=${self:-.}
BASEDIR=$(cd "$self" && pwd -P)

LOG="$BASEDIR/health-bar.log"

# Keep the log from growing without bound across launches.
if [ -f "$LOG" ] && [ "$(wc -c <"$LOG")" -gt 1048576 ]; then
    : >"$LOG"
fi

log() {
    stamp=$(date -u '+%Y-%m-%dT%H:%M:%SZ' 2>/dev/null) || stamp='?'
    printf '%s %-8s %s\n' "$stamp" 'run.sh' "$1" >>"$LOG" 2>/dev/null || true
}

# Bail out early if Steam is launching the Windows build. Under Proton the
# chain ends in "proton waitforexitandrun .../Silksong.exe", and the rotation
# below would splice this script between the two, which Proton then tries to
# run under Wine. Catch it before that happens.
for arg in "$@"; do
    case "$arg" in
        *.exe | *.EXE | */proton | */proton.sh)
            log "FAILED: Proton chain detected ($arg)"
            echo "silksong-health-bar: Steam is launching the Windows build under Proton." >&2
            echo "  This mod only works with the native Linux build. In Steam, open" >&2
            echo "  Properties > Compatibility for Silksong and clear the override that" >&2
            echo "  forces a compatibility tool, then launch again." >&2
            exit 1
            ;;
    esac
done

# Steam hands us the whole bootstrap chain, not just the game:
#
#   reaper SteamLaunch AppId=1030300 -- .../_v2-entry-point --verb=... -- .../game
#
# Exporting LD_PRELOAD around all of that pushes a 64-bit library into Steam's
# 32-bit helpers, which is where "wrong ELF class: ELFCLASS64" comes from, and
# the container may not even see our path yet. So splice this script back in
# immediately before the game binary and re-exec the chain. The second pass has
# no SteamLaunch argument, runs inside the container, and sets up the preload
# for the game process alone.
for arg in "$@"; do
    if [ "$arg" = "SteamLaunch" ]; then
        log "steam bootstrap detected, re-entering before the game binary"
        rotated=0
        max=$#
        while [ $rotated -lt $max ]; do
            # The game binary is the argument prefixed by the working
            # directory, which Steam sets to the game's install folder.
            if [ "$1" != "${1#"${PWD%/}/"}" ]; then
                to_rotate=$(($# - rotated))
                set -- "$@" "$BASEDIR/run.sh"
                while [ $((to_rotate -= 1)) -ge 0 ]; do
                    set -- "$@" "$1"
                    shift
                done
                exec "$@"
            else
                set -- "$@" "$1"
                shift
                rotated=$((rotated + 1))
            fi
        done
        log "FAILED: no argument under $PWD, cannot find the game binary"
        echo "silksong-health-bar: could not determine the game executable" >&2
        exit 1
    fi
done

if [ $# -eq 0 ]; then
    log "FAILED: no game executable given"
    echo "silksong-health-bar: usage: run.sh <game executable> [args]" >&2
    echo "  in Steam, set the launch options to: $BASEDIR/run.sh %command%" >&2
    exit 1
fi

game="$1"
shift

if [ ! -x "$game" ]; then
    log "FAILED: not executable: $game"
    echo "silksong-health-bar: not executable: $game" >&2
    exit 1
fi

# Second line of defence, in case the chain reached us some other way. "MZ" is
# the first two bytes of every Windows executable. Read them directly rather
# than shelling out to file(1), which the Steam runtime container may not have.
if [ "$(dd if="$game" bs=1 count=2 2>/dev/null)" = "MZ" ]; then
    log "FAILED: $game is a Windows binary"
    echo "silksong-health-bar: that is the Windows build, not the native Linux one." >&2
    echo "  Clear the compatibility override for Silksong in Steam, then launch again." >&2
    exit 1
fi

log "target   $game"
log "loader   $BASEDIR/SilksongHealthBar.dll"

# Clear anything inherited, so a stale variable cannot change our behaviour.
unset DOORSTOP_BOOT_CONFIG_OVERRIDE
unset DOORSTOP_MONO_DLL_SEARCH_PATH_OVERRIDE
unset DOORSTOP_MONO_DEBUG_ENABLED
unset DOORSTOP_MONO_DEBUG_SUSPEND
unset DOORSTOP_MONO_DEBUG_ADDRESS
unset DOORSTOP_CLR_RUNTIME_CORECLR_PATH
unset DOORSTOP_CLR_CORLIB_DIR

DOORSTOP_ENABLED=1
DOORSTOP_TARGET_ASSEMBLY="$BASEDIR/SilksongHealthBar.dll"
export DOORSTOP_ENABLED DOORSTOP_TARGET_ASSEMBLY

# Doorstop finds the game's Managed folder itself and exports
# DOORSTOP_MANAGED_FOLDER_DIR for the loader to read.
LD_LIBRARY_PATH="$BASEDIR${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
LD_PRELOAD="libdoorstop.so${LD_PRELOAD:+:$LD_PRELOAD}"
export LD_LIBRARY_PATH LD_PRELOAD

log "exec"
exec "$game" "$@"
