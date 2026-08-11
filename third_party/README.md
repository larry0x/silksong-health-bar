# Third-party binaries

## `libdoorstop.so`

Unity Doorstop is the shim that gets managed code into a Unity Mono game. It is
an `LD_PRELOAD` library that hooks `mono_jit_init_version`, then loads and calls
`Doorstop.Entrypoint.Start()` in an assembly of our choosing. Nothing else here
can do that job, so it is the one binary this project ships.

The file is shipped unmodified.

| | |
|---|---|
| Project | [NeighTools/UnityDoorstop](https://github.com/NeighTools/UnityDoorstop) |
| Version | 4.5.0 |
| Archive | `doorstop_linux_release_4.5.0.zip`, entry `x64/libdoorstop.so` |
| URL | <https://github.com/NeighTools/UnityDoorstop/releases/download/v4.5.0/doorstop_linux_release_4.5.0.zip> |
| Architecture | ELF 64-bit LSB shared object, x86-64, stripped |
| Size | 31376 bytes |
| sha256 | `07ec6ee28c7d200c000ba9db6dfecec466a6ed449194a37decb719bf5321aee0` |
| License | LGPL-2.1, see `UnityDoorstop-LICENSE` |

To verify the copy in this repository:

```sh
sha256sum third_party/libdoorstop.so
```

To refresh it after an upstream release:

```sh
curl -sL -o /tmp/doorstop.zip \
  https://github.com/NeighTools/UnityDoorstop/releases/download/vX.Y.Z/doorstop_linux_release_X.Y.Z.zip
unzip -p /tmp/doorstop.zip x64/libdoorstop.so > third_party/libdoorstop.so
```

Then update the version, size, and hash in the table above.

### The verbose build

The same release also publishes `doorstop_linux_verbose_X.Y.Z.zip`. That build
prints Doorstop's own diagnostics to stderr: which Mono library it found, which
assembly it is loading, and whether the entrypoint was called. It is the tool to
reach for when the game starts but `health-bar.log` never appears.

Swap it in by replacing the symlink in `out/` with a real file, so the copy
tracked here is left alone:

```sh
curl -sL -o /tmp/doorstop-verbose.zip \
  https://github.com/NeighTools/UnityDoorstop/releases/download/v4.5.0/doorstop_linux_verbose_4.5.0.zip
rm out/libdoorstop.so
unzip -p /tmp/doorstop-verbose.zip x64/libdoorstop.so > out/libdoorstop.so
```

Its output goes to the game's stderr, which Steam collects. Launch the game from
a terminal instead of Big Picture to see it directly:

```sh
steam -applaunch 1030300
```

Run `just build` to put the quiet build back: it recreates the symlink.
