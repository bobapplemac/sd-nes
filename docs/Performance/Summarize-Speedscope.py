"""Rank exclusive leaves and inclusive frames for one .NET sampled OS thread."""

import argparse
import collections
import json


def intervals(profile):
    if profile["type"] == "sampled":
        yield from zip(profile["samples"], profile["weights"])
        return

    stack = []
    last = profile["startValue"]
    for event in profile["events"]:
        duration = event["at"] - last
        if duration > 0 and stack:
            yield tuple(stack), duration
        if event["type"] == "O":
            stack.append(event["frame"])
        elif stack.pop() != event["frame"]:
            raise ValueError("Unbalanced Speedscope frame")
        last = event["at"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path")
    parser.add_argument("thread", type=int)
    parser.add_argument("--root", default="", help="Only include stacks containing this frame text")
    parser.add_argument("--cpu", action="store_true", help="Use the exporter’s CPU_TIME-classified intervals only")
    arguments = parser.parse_args()
    with open(arguments.path, encoding="utf-8-sig") as stream:
        trace = json.load(stream)
    profile, = [p for p in trace["profiles"] if p["name"].startswith(f"Thread ({arguments.thread})")]
    frames = [frame["name"] for frame in trace["shared"]["frames"]]
    inclusive = collections.Counter()
    exclusive = collections.Counter()
    total = 0.0
    for stack, weight in intervals(profile):
        names = [frames[index].split("(", 1)[0] for index in stack]
        if arguments.cpu:
            if not names or names[-1] != "CPU_TIME":
                continue
            names.pop()
        if not names or not any(arguments.root in name for name in names):
            continue
        total += weight
        exclusive[names[-1]] += weight
        for name in set(names):
            inclusive[name] += weight
    if not total:
        raise SystemExit("No matching sampled stacks")
    print(f"Thread {arguments.thread}, selected stack weight {total:.2f} {profile['unit']}")
    for label, counts in (("inclusive", inclusive), ("exclusive", exclusive)):
        print(label)
        for name, weight in counts.most_common(25):
            print(f"  {weight / total:6.2%}  {name}")


if __name__ == "__main__":
    main()
