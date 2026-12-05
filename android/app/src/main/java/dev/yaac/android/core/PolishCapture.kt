package dev.yaac.android.core

import kotlinx.serialization.json.*

/** Disposable capture builds only. All data is synthetic and actions have no host side effects. */
internal object PolishCapture {
    var enabled = false
    var requiredUpdate = false
    val requiredSettings = buildJsonObject {
        put("mode", "updateNeeded")
        put("title", "Update YAAC")
        put("detail", "The synthetic hub requires a newer version of YAAC before connecting.")
    }
    private fun action(id: String, label: String) = buildJsonObject {
        put("id", id); put("label", label); put("enabled", true)
    }
    private fun row(id: String, title: String, age: String, workers: Int = 0, tone: String = "idle", branch: String = "main") = buildJsonObject {
        put("id", "demo/fixture-$id"); put("title", title); put("right", age); put("tone", tone)
        put("selected", id == "layout"); put("unseen", id == "index")
        put("actions", JsonArray(listOf(action("copyId", "Copy thread ID"))))
        putJsonObject("line2") {
            put("logo", "M10 1L12 7L18 3L15 9L21 10L15 12L18 18L12 15L10 21L8 15L2 18L6 12L0 10L6 8L2 3L8 7Z")
            put("logoColor", "#D2896F"); put("branch", branch); put("added", 2); put("workers", workers)
            if (branch != "main") { put("modified", 2); put("ahead", 2); put("behind", 94) }
        }
    }

    private fun section(id: String, label: String, vararg rows: JsonObject, older: Boolean = rows.isNotEmpty()) = buildJsonObject {
        put("id", id)
        putJsonObject("header") {
            put("label", label)
            if (rows.isNotEmpty()) put("toggle", action("section.toggle", "Collapse $label"))
            put("actions", JsonArray(listOf(action("section.newThread", "New Thread"))))
        }
        put("rows", JsonArray(rows.toList()))
        put("emptyGroup", rows.isEmpty() && !older)
        if (older) put("older", JsonArray(listOf(action("section.olderFetch", "Show older"))))
    }

    private val sections = JsonArray(listOf(
        section("studio", "Studio",
            row("list", "Redesign the sidebar for the new workspace", "17m", 84),
            row("review", "Review navigation across the three clients", "6h", 1),
            row("index", "Investigate the worker index and app startup", "1d"),
            row("layout", "Android layouts for the transcript and list", "4d", 82)),
        section("relay", "Relay",
            row("port", "Reconcile a long-running branch with upstream", "1d", 51, branch = "relay/forward")),
        section("bench", "Benchmark",
            row("scale", "Orchestrating a thousand synthetic worker tasks", "2d", 6, tone = "running")),
        section("archive-tools", "Archive Tools"),
        section("notes-lab", "Notes Lab"),
    ))

    fun sidebar(live: JsonElement?): JsonElement? =
        if (live is JsonObject) JsonObject(live + ("sections" to sections)) else live

    const val hubSummary = "2 hubs · showing Studio"
    val builds = listOf("Studio 0.1.0+1090", "Example Workstation 0.1.0+1087")
    private val workstation = buildJsonObject {
        put("id", "host.update")
        put("label", "YAAC on Example Workstation")
        put("detail", "Example Workstation runs YAAC 0.1.0+1087; this device runs 0.1.0+1090.")
        put("status", "Example Workstation is updating… This device reconnects when the host is ready.")
    }
    private val remote = buildJsonObject {
        put("id", "host.update")
        put("label", "YAAC on Example Build Host")
        put("detail", "This hub can update after its running work settles.")
        put("actions", JsonArray(listOf(action("updates.host", "Update"))))
    }
    val cards: List<UpdateCards.Card>
        get() = if (requiredUpdate) listOf(UpdateCards.Card.Phone(
            requireNotNull(BuildLabel.parse("0.1.0+1091")), UpdateCards.Source.Hub, "Studio",
        )) else hubCards

    private val hubCards = listOf(
        UpdateCards.Card.Hub("fixture-host", "Example Workstation", "0.1.0+1087", "0.1.0+1090", workstation),
        UpdateCards.Card.Hub("fixture-build", "Example Build Host", "0.1.0+1089", "0.1.0+1090", remote),
        UpdateCards.Card.Daemon("fixture-host", "Example Workstation", "dev", "Dev Target",
            "yaacd on Dev Target will update when the current turns end.", canUpdateNow = false, requiresConfirmation = false),
    )
}
