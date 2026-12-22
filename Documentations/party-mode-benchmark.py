"""Replay a consented Party Mode corpus locally and score paired transcript results."""

import argparse
import collections
import json
import pathlib
import subprocess
import tempfile
import time
import unicodedata
import wave


def read_cases(path):
    with path.open(encoding="utf-8") as source:
        rows = [json.loads(line) for line in source if line.strip()]
    cases = {row["case_id"]: row for row in rows}
    if not cases or len(cases) != len(rows):
        raise ValueError(f"{path} needs nonempty, unique case IDs.")
    return cases


def normalize(text):
    folded = unicodedata.normalize("NFKC", text).casefold()
    words = "".join(character if character.isalnum() else " " for character in folded)
    return " ".join(words.split())


def replay(args):
    cases = read_cases(args.manifest)
    with tempfile.TemporaryDirectory(prefix="musicmania-stt-") as directory, args.output.open(
        "x", encoding="utf-8"
    ) as output:
        scratch = pathlib.Path(directory)
        for index, (case_id, case) in enumerate(cases.items()):
            wav = args.manifest.parent / case["audio"]
            with wave.open(str(wav), "rb") as source:
                if (source.getframerate(), source.getnchannels(), source.getsampwidth()) != (16000, 1, 2):
                    raise ValueError(f"{case_id} needs 16 kHz mono PCM16.")

            target = scratch / str(index)
            started = time.monotonic()
            observation = {"case_id": case_id, "text": ""}
            try:
                subprocess.run(
                    [
                        str(args.whisper), "-m", str(args.model), "-f", str(wav),
                        "-l", "auto", "-ojf", "-of", str(target),
                    ],
                    check=True,
                    timeout=args.timeout,
                    capture_output=True,
                )
                result = json.loads(target.with_suffix(".json").read_text(encoding="utf-8"))
                observation["text"] = " ".join(part["text"].strip() for part in result["transcription"])
                observation["raw"] = result
            except subprocess.TimeoutExpired:
                observation["error"] = "timeout"
            except subprocess.CalledProcessError:
                observation["error"] = "transcription_failed"

            observation["wall_ms"] = round((time.monotonic() - started) * 1000)
            output.write(json.dumps(observation, ensure_ascii=False) + "\n")


def score(args):
    cases = read_cases(args.manifest)
    results = read_cases(args.results)
    if cases.keys() != results.keys():
        raise ValueError("Both files need the same case IDs. Record failures as empty transcripts.")

    totals = collections.defaultdict(collections.Counter)
    for case_id, case in cases.items():
        result = results[case_id]
        count = totals[case["condition"]]
        if case["expected_action"] == "none":
            if "committed_action" in result:
                count["negatives_scored"] += 1
                count["false_commits"] += result["committed_action"] not in (None, "none")
            else:
                count["negatives_without_turn_data"] += 1
            continue

        count["positive_turns"] += 1
        references = [case["text"], *case.get("text_variants", [])]
        text = normalize(result["text"])
        count["exact_transcripts"] += bool(text) and text in {normalize(item) for item in references}
        if "committed_action" in result:
            count["turns_with_action_data"] += 1
            correct = result["committed_action"] == case["expected_action"]
            if "expected_grade" in case:
                correct &= result.get("grade") == case["expected_grade"]
            count["correct_first_turns"] += correct
    print(json.dumps(totals, ensure_ascii=False, indent=2, sort_keys=True))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    local = commands.add_parser("replay", help="Transcribe the manifest's WAVs with whisper-cli.")
    local.add_argument("manifest", type=pathlib.Path)
    local.add_argument("output", type=pathlib.Path)
    local.add_argument("--whisper", type=pathlib.Path, required=True)
    local.add_argument("--model", type=pathlib.Path, required=True)
    local.add_argument("--timeout", type=int, default=120)
    local.set_defaults(run=replay)
    compare = commands.add_parser("score", help="Compare one provider's JSONL results with the manifest.")
    compare.add_argument("manifest", type=pathlib.Path)
    compare.add_argument("results", type=pathlib.Path)
    compare.set_defaults(run=score)
    args = parser.parse_args()
    args.run(args)


if __name__ == "__main__":
    main()
