# Round 3 combined WPF proof

The exact source `b4b6290a4fe736f0ccc879d7305f93c560942575` integrates A09, B04 and B08. The Arch package used the exact cached Windows controller from `2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce`. [Package SHA-256](windows-package.sha256).

The serial Windows VM job `71b6c8f4c02f45bfa913abc88da22a44` ran all six named fixtures in session 2. All passed and produced PNG and anchor sidecars. [VM receipt](after/receipt.json).

Both themes have the same scoped rectangles in x/y/w/h DIP.

| Fixture | Control | Visual | Hit |
| --- | --- | --- | --- |
| `36@usage` | Sidebar p1 disclosure | `[8,256,424,32]` | `[8,256,317,32]` |
| `36@usage` | Sidebar p1 discovery badge | `[329,260,43,24]` | `[329,256,43,32]` |
| `36@usage` | Composer Agents | `[805,758,80,32]` | `[805,758,80,32]` |
| `narrow-720x600-chat` | Composer Agents | `[413,530,80,32]` | `[413,530,80,32]` |
| `term-panel-open` | Terminal opener | `[669,370,28,28]` | `[669,370,28,28]` |

The measured anchors exactly match their respective component captures, including text where present. Decoded pixels and named regions are identical to the primary component in all six pairs. The only further anchor changes relative to those references are the intended B04 hit in Usage and the B08 selector height in the terminal scene. [Exact comparison and reference digests](comparison.json).

Component evidence revisions are A09 `5ee289796eb97469b52b6198203f399ab1366ebf`, B04 `4058628289bd6fa57fecf740d8821932f29a1b0e`, and B08 `6c4c3156be034836813c709c2706abbd9457c894`. Native probes were not rerun. The optional default fleet smoke was deferred while Settings and Commander shared the VM queue.
