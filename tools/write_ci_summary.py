#!/usr/bin/env python3
"""Render a Markdown summary for the offline CI run."""

import argparse
import json
import os
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PASS = "✅"
FAIL = "❌"
WARN = "⚠️"


def read_report(path):
    if not path or not path.is_file():
        return None
    return json.loads(path.read_text(encoding="utf-8"))


def mark(ok):
    return PASS if ok else FAIL


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", default=str(ROOT / "build" / "offline" / "ci-report.json"))
    parser.add_argument("--yaml-report", default=str(ROOT / "build" / "offline" / "yaml-report.json"))
    parser.add_argument("--summary", default=os.environ.get("GITHUB_STEP_SUMMARY", ""))
    args = parser.parse_args()

    lines = ["## Slime CI 摘要", "", "### 离线检查", ""]
    report = read_report(Path(args.report))
    if report:
        tests = report.get("tests") or []
        passed = sum(1 for test in tests if test.get("passed"))
        all_passed = bool(tests) and passed == len(tests)
        lines += [
            f"- 状态：{mark(all_passed)} {passed}/{len(tests)} 项通过",
            f"- .NET SDK：`{report.get('sdkVersion', '')}`",
            f"- dotnet：`{report.get('dotnetPath', '')}`",
            f"- Roslyn：`{report.get('compilerPath', '')}`",
            f"- 总耗时：{report.get('elapsedSeconds', '')} s",
            "",
            "| 检查项 | 结果 | 耗时 (s) |",
            "|---|---:|---:|",
        ]
        for test in tests:
            lines.append(
                f"| {test.get('name', '')} | {mark(bool(test.get('passed')))} | {test.get('seconds', '')} |"
            )
        resources = report.get("resources") or {}
        if resources:
            labels = [
                ("kanimSets", "KAnim 套件"),
                ("clips", "动画 clip"),
                ("frames", "动画帧"),
                ("packageFiles", "离线包资源文件"),
                ("icons", "图标"),
                ("portraits", "肖像"),
                ("movies", "过场文件（movies，离线包内）"),
                ("movieSources", "源过场文件（仅离线核对，不复制）"),
            ]
            lines += ["", "### 资源统计", "", "| 项目 | 数量 |", "|---|---:|"]
            for key, label in labels:
                if key in resources and resources[key] is not None:
                    lines.append(f"| {label} | {resources[key]} |")
    else:
        lines.append(f"- 状态：{WARN} 未找到 `ci-report.json`（离线检查可能尚未运行）")

    yaml_report = read_report(Path(args.yaml_report))
    lines += ["", "### YAML 配置校验", ""]
    if yaml_report:
        yaml_ok = bool(yaml_report.get("passed"))
        lines += [
            f"- 状态：{mark(yaml_ok)}",
            f"- 文件数：{len(yaml_report.get('files') or [])}",
            f"- 耗时：{yaml_report.get('elapsedSeconds', '')} s",
        ]
        if yaml_report.get("error"):
            lines.append(f"- 错误：`{yaml_report['error']}`")
    else:
        lines.append(f"- 状态：{WARN} 未找到 `yaml-report.json`（YAML 校验可能尚未运行）")

    markdown = "\n".join(lines) + "\n"
    if args.summary:
        summary_path = Path(args.summary)
        summary_path.parent.mkdir(parents=True, exist_ok=True)
        with summary_path.open("a", encoding="utf-8") as handle:
            handle.write(markdown)
    else:
        if hasattr(sys.stdout, "reconfigure"):
            sys.stdout.reconfigure(encoding="utf-8")
        sys.stdout.write(markdown)

    return 0


if __name__ == "__main__":
    sys.exit(main())
