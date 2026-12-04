import argparse
import json
from pathlib import Path

parser = argparse.ArgumentParser(description="Check source-matched native Inbox traces and receipts.")
parser.add_argument("baseline", type=Path)
parser.add_argument("candidate", type=Path)
parser.add_argument("report", type=Path)
args = parser.parse_args()

def read(path):
    return json.loads(path.read_text())

summary = ["Proof\tTheme\tSession\tJob\tSteps passed\tForeground matched\tClipboard restored\tExact key sequence"]
for proof, expected in (("validation", 16), ("edit", 19)):
    directory = args.candidate / proof
    receipt = read(directory / "receipt.json")
    assert len(receipt["fixtures"]) == 2
    assert {fixture["theme"] for fixture in receipt["fixtures"]} == {"dark", "light"}
    assert all(fixture["passed"] for fixture in receipt["fixtures"])
    for path in sorted(directory.glob("*.probe.json")):
        trace = read(path)
        before = read(args.baseline / proof / path.name)
        keys = [event["key"] for event in trace["events"]]
        assert trace["passed"] and len(keys) - 1 == expected
        assert all(event["foregroundHwnd"] == trace["hwnd"] for event in trace["events"])
        assert all(event["matched"] for event in trace["events"][1:])
        assert keys == [event["key"] for event in before["events"]]
        if proof == "edit":
            assert trace["clipboardRestored"] is True
        summary.append("\t".join(map(str, (proof, path.name.split("--")[0], trace["session"],
                    receipt["job"], expected, True, trace.get("clipboardRestored", "n/a"), True))))
assert len(summary) == 5
(args.report / "native.tsv").write_text("\n".join(summary) + "\n")
