"""Summarize repeated unprofiled benchmark trials as CSV."""

import argparse
import collections
import csv
import statistics

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("paths", nargs="+", help="CSV files from Run-Benchmarks.ps1")
parser.add_argument("--after", default="", help="Ignore trials starting before this ISO-8601 UTC timestamp")
arguments = parser.parse_args()

groups = collections.defaultdict(list)
for path in arguments.paths:
    with open(path, newline="", encoding="utf-8-sig") as stream:
        for row in csv.DictReader(stream):
            if row["start_utc"] >= arguments.after:
                groups[row["scenario"]].append(row)

print("scenario,n,median_edges_per_s,min_edges_per_s,max_edges_per_s,median_ns_per_edge,median_process_cpu_ns_per_edge,"
      "median_worker_cpu_percent,median_bytes_per_edge,gen0_range,gen1_range,gen2_range")
for scenario, rows in groups.items():
    rates = [int(row["edges_per_s"]) for row in rows]
    cpu_percent = [100 * float(row["thread_cpu_s"]) / float(row["wall_s"]) for row in rows]
    allocation = [int(row["allocated_bytes"]) / int(row["edges"]) for row in rows]
    process_cpu = [1e9 * float(row["process_cpu_s"]) / int(row["edges"]) for row in rows]
    gc_ranges = []
    for field in ("gen0", "gen1", "gen2"):
        counts = [int(row[field]) for row in rows]
        gc_ranges.append(f"{min(counts)}–{max(counts)}")
    worker_cpu = f"{statistics.median(cpu_percent):.1f}" if min(float(row["wall_s"]) for row in rows) >= 1 else "n/a"
    median = statistics.median(rates)
    print(f"{scenario},{len(rates)},{median:.0f},{min(rates)},{max(rates)},{1e9 / median:.1f},"
          f"{statistics.median(process_cpu):.1f},"
          f"{worker_cpu},{statistics.median(allocation):.2f},{','.join(gc_ranges)}")
