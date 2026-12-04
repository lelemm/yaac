# P591 page-button activation modality

Source `632bb7f0759ee47a3f11d2344be9cdb6068591be`, based on the reviewed P591 implementation `adcac950bf3479cb2847d9a5d70e45271fd0b5fe`. The native button style and the shared scrollbar, page placement and page copy stay as previously verified.

The source follows the sidebar HeaderMore event pattern. Preview Enter and Space explicitly request focus continuity for the shared page start. WPF's ordinary Click can make the same request when the page button already owns keyboard focus from a non-pointer action, covering assistive activation through the button. Preview primary-down identifies pointer focus and clears any prior focus request. The Click still pages the rail. Its response has no focus request to move focus or the keyboard cursor to the rail. Wheel, drag and transcript follow also clear the request.

A still-present keyboard-focused button retains focus after a repaint. The endpoint handoff requires the originating focused button to disappear on a changed window start that matches its request, at the same measured viewport size. The handler reads page start before keeping it in the callback. The initial retake of `a72dbbb60bf9f279ef7cdbe703769cda0239db6f` caught a deferred read after disposal of the frame's JSON document. [Initial retake](initial-retake/receipt.json).

[Exact package hashes](runtime-manifest.tsv).

The exact final package passed both themes with the original Enter plan and a separate Space plan. The earlier button keeps focus as the rail pages. Tab reaches the later button and activating it returns focus to the rail when that button disappears. The latest prompt stays realized and the transcript's jump pill stays absent throughout paging. The original Enter plan also verifies Home, End and direct transcript navigation. [Enter retake](final-page-retake/receipt.json) and [Space retake](final-space-retake/receipt.json).

Primary-pointer and assistive activation were reviewed through the WPF handler and template paths. The native retakes exercised keyboard activation.
