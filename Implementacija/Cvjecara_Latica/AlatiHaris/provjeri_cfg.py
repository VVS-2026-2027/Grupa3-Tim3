from collections import Counter
from fractions import Fraction
from pathlib import Path
import re

directory = Path(__file__).parent
graph = (directory / "KontrolniGraf.dot").read_text(encoding="utf-8")
edges = [(int(a), int(b)) for a, b in re.findall(r"n(\d+) -> n(\d+)", graph)]
nodes = {node for edge in edges for node in edge}
paths = (directory / "../../../HarisTucakovic.md").read_text(encoding="utf-8")
path_rows = re.findall(r"^\| P\d+ \| [^|]+ \| ([\d →]+) \|$", paths, re.MULTILINE)

pivots = {}
for row in path_rows:
    path = [int(node) for node in row.split(" → ")]
    visits = Counter(zip(path, path[1:]))
    assert path[0] == 1 and path[-1] == 30 and visits.keys() <= set(edges)
    values = [Fraction(visits[edge]) for edge in edges]
    for i in range(len(edges)):
        if not values[i]:
            continue
        if i not in pivots:
            pivots[i] = [value / values[i] for value in values]
            break
        factor = values[i]
        values = [value - factor * pivot for value, pivot in zip(values, pivots[i])]

complexity = len(edges) - len(nodes) + 2
assert len(path_rows) == len(pivots) == complexity
print(f"N={len(nodes)}; E={len(edges)}; P=1; V(G)={complexity}; rang vektora grana={len(pivots)}")
