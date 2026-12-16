"""Turn W. Schwotzer's cputest.txt (FLEX assembler syntax) into a file lwasm accepts.

Usage: python tools/cputest_prep.py SOURCE OUTPUT
The source stays outside this repository (flexemu, GPL-2.0); only the result in build/ is used.
"""
import re
import sys

source, output = sys.argv[1], sys.argv[2]
lines = []
for line in open(source, encoding="latin-1").read().splitlines():
    # FCC 'text',EOT  ->  FCC 'text' / FCB EOT
    m = re.match(r"^(\S*\s+FCC\s+)('[^']*')\s*,\s*(\S+)(.*)$", line)
    if m:
        lines.append(m.group(1) + m.group(2))
        lines.append("       FCB   " + m.group(3) + m.group(4))
    elif re.match(r"^\s+(IF\s+\*>|ERR\s|ENDIF)", line):
        # FLEX's size check; lwasm has no ERR. Dropped: the size is checked when loading.
        continue
    else:
        lines.append(line)
open(output, "w", encoding="latin-1", newline="\n").write("\n".join(lines) + "\n")
