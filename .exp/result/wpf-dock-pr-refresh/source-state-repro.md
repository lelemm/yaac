# Source-state reproduction for the inline PR menu

Use the Billing state from the existing fleet PR controller test. The primary is `#33343`, the branch's other PR is `#33301`, and the first two context actions are Create and Copy. In the constrained dock, the `+1` segment is hidden, so opening the context menu appends **Also from this branch** with a child that calls `openOther(33301)`.

Deliver a refreshed badge with the same enabled primary and exact same action list, with an empty `Others` list. This isolates the data change reported by the reviewer. The open fallback has retained a handler for a PR that the controller now rejects.

| Source condition | Prior behavior at 2111aef0 | Behavior at 07ab9918 |
| --- | --- | --- |
| Open inline fallback. Primary/actions unchanged. `Others: [33301] → []`. | Only the separate +N popup checks Others. The context menu stays open with the captured 33301 handler. | The inline fallback's menu closes and an enabled visible #33343 receives focus. Reopening rebuilds from the refreshed badge and has no Other submenu. |
| Same conditions, but PR `#33399` replaces `#33301`. | The old option remains. | The menu closes. On reopen, the new option captures 33399. |
| Open inline fallback, unchanged Others, identical actions. | Menu stays open. | Menu stays open. |
| Standard badge or a visible separate +N list, changed Others. | Existing separate popup closes. Standard context menu remains open when actions are unchanged. | Same behavior. The close guard requires an active context menu with a rendered inline fallback. |
| Same Other PR number, but its label or availability changes. | The open fallback has previous label and enablement. | Value equality detects the change and closes the stale fallback. |

This is a source-state walk-through of `PullRequestBadge.UpdateBadge`, `UpdateMenuItems`, and the shared controller's `openOther` guard. The native key probe exercises the existing synthetic menu with stable data. It does not inject a changing refresh response into the Windows renderer.
