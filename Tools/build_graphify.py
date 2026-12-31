#!/usr/bin/env python3
"""Rebuild the Monolith graphify AST knowledge graph across C# assemblies."""

from __future__ import annotations

import argparse
import os
import subprocess
import sys
import tempfile
from pathlib import Path

TARGETS: list[tuple[str, list[str]]] = [
    ("Content.Shared", []),
    ("Content.Server", []),
    ("Content.Client", []),
    ("Content.Shared.Database", []),
    ("Content.Server.Database", ["--exclude", "Migrations/"]),
]


def run_step(cmd: list[str], env: dict[str, str], cwd: Path, dry_run: bool) -> None:
    """Execute one graphify CLI step or print it in dry-run mode."""
    print("+", " ".join(cmd), flush=True)
    if dry_run:
        return
    subprocess.run(cmd, env=env, cwd=cwd, check=True)


def check_runtime(python_exe: str, env: dict[str, str]) -> None:
    """Verify graphify and numpy can be imported by the selected Python interpreter."""
    probe = "import graphify, numpy"
    proc = subprocess.run(
        [python_exe, "-c", probe],
        env=env,
        capture_output=True,
        text=True,
    )
    if proc.returncode == 0:
        return
    print("error: graphify/numpy runtime check failed:", file=sys.stderr)
    if proc.stderr:
        print(proc.stderr.strip(), file=sys.stderr)
    print(
        "\nInstall graphify with:\n"
        f"  {python_exe} -m pip install --user graphifyy\n"
        "Note: on older x86-64 CPUs without AVX/SSE4.2, pin numpy==2.3.5:\n"
        f"  {python_exe} -m pip install --user \"numpy==2.3.5\"",
        file=sys.stderr,
    )
    sys.exit(proc.returncode or 1)


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Build and merge Monolith code-only AST graphs into graphify-out/graph.json."
    )
    parser.add_argument(
        "--python",
        default=sys.executable,
        help="Python executable with graphifyy installed (default: current interpreter).",
    )
    parser.add_argument(
        "--html",
        action="store_true",
        help="Also generate HTML visualization (omitted by default for >5000-node graphs).",
    )
    parser.add_argument(
        "--enable-llm",
        action="store_true",
        help="Allow configured LLM backend for community labeling (default: GRAPHIFY_BACKEND=none).",
    )
    parser.add_argument(
        "--skip-sub-reports",
        action="store_true",
        help="Skip generating per-project GRAPH_REPORT.md inside graphify-out/sub/*.",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="Print commands without running graphify.",
    )
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    repo_root = Path(__file__).resolve().parent.parent
    graphify_out = repo_root / "graphify-out"
    sub_root = graphify_out / "sub"

    env = os.environ.copy()
    if not args.enable_llm and "GRAPHIFY_BACKEND" not in env:
        env["GRAPHIFY_BACKEND"] = "none"

    if not args.dry_run:
        check_runtime(args.python, env)
        graphify_out.mkdir(parents=True, exist_ok=True)

    sub_graphs: list[str] = []
    viz_args = [] if args.html else ["--no-viz"]

    for name, extra_args in TARGETS:
        target_dir = repo_root / name
        if not target_dir.is_dir():
            print(f"warning: skipping missing directory {name}", file=sys.stderr)
            continue

        out_dir = sub_root / name
        run_step(
            [
                args.python,
                "-m",
                "graphify",
                "extract",
                name,
                "--code-only",
                "--out",
                str(out_dir),
                *extra_args,
            ],
            env,
            repo_root,
            args.dry_run,
        )
        if not args.skip_sub_reports:
            run_step(
                [
                    args.python,
                    "-m",
                    "graphify",
                    "cluster-only",
                    str(out_dir),
                    *viz_args,
                ],
                env,
                repo_root,
                args.dry_run,
            )
        sub_graphs.append(str(out_dir / "graphify-out" / "graph.json"))

    if len(sub_graphs) < 2:
        print("error: need at least two extracted subgraphs to merge.", file=sys.stderr)
        return 1

    with tempfile.NamedTemporaryFile(
        prefix="graphify_merged_", suffix=".json", delete=False
    ) as tmp:
        merged_raw = Path(tmp.name)

    try:
        run_step(
            [
                args.python,
                "-m",
                "graphify",
                "merge-graphs",
                *sub_graphs,
                "--out",
                str(merged_raw),
            ],
            env,
            repo_root,
            args.dry_run,
        )

        # Remove existing graph.json before final clustering so pruning redundant
        # cross-project external stubs does not trigger the shrink guard.
        final_graph = graphify_out / "graph.json"
        if not args.dry_run and final_graph.exists():
            final_graph.unlink()

        run_step(
            [
                args.python,
                "-m",
                "graphify",
                "cluster-only",
                ".",
                "--graph",
                str(merged_raw),
                *viz_args,
            ],
            env,
            repo_root,
            args.dry_run,
        )
        # Ensure LF line endings for tracked GRAPH_REPORT.md (Tools/check_crlf.py).
        report_path = graphify_out / "GRAPH_REPORT.md"
        if not args.dry_run and report_path.is_file():
            raw_bytes = report_path.read_bytes()
            if b"\r\n" in raw_bytes:
                report_path.write_bytes(raw_bytes.replace(b"\r\n", b"\n"))
    finally:
        if merged_raw.exists():
            merged_raw.unlink()

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
