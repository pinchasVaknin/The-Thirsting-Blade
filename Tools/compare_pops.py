"""What leaps while walking: python compare_pops.py <folder of the run> <folder of the run with -finest>. Both made by TheThirstingBlade.exe -pops <folder>.
The difference of the two is what is missing in the picture; where it changes suddenly, something was swapped. 1 is hardly seen, above 4 it catches the eye."""
import sys, os, collections
import numpy as np

W, H, B = 320, 180, 10


def load(folder):
    raw = np.memmap(os.path.join(folder, "frames.raw"), np.uint8, "r").reshape(-1, H, W, 3)
    return raw.astype(np.float32) @ np.array([.25, .5, .25], np.float32)


run, best = load(sys.argv[1]), load(sys.argv[2])
cuts, names = [], {}
for line in open(os.path.join(sys.argv[1], "names.txt"), encoding="utf-8"):
    kind, frame, *rest = line.split()
    if kind == "cut": cuts.append(int(frame))
    else: names[int(frame)] = rest
missing = run - best; n = len(missing)
change = np.abs(np.diff(missing, axis=0)).reshape(n - 1, H // B, B, W // B, B).mean(axis=(2, 4)).reshape(n - 1, -1)  # change[f]: from f to f + 1
calm = np.sort(np.stack([np.roll(change, k, axis=0) for k in (-3, -2, 2, 3)]), axis=0)[2]
pop = np.maximum(change - calm, 0)
for c in cuts + [n]: pop[max(0, c - 5):c + 4] = 0
total = collections.Counter(); worst = {}
for f, b in zip(*np.nonzero(pop > 1)):
    who, away = names[(f + 7) // 15 * 15 if (f + 7) // 15 * 15 in names else f // 15 * 15][b].split(":")
    total[who] += pop[f, b]
    if pop[f, b] > worst.get(who, (0,))[0]: worst[who] = (pop[f, b], f + 1, int(b), away)
print(f"frames {n}  POPS over 2: {(pop > 2).sum()}  over 4: {(pop > 4).sum()}  over 8: {(pop > 8).sum()}  frames with one over 4: {(pop > 4).any(axis=1).sum()}  sum {pop[pop > 1].sum():.0f}  missing {np.abs(missing).mean():.2f}")
for who, much in total.most_common(14): print(f"  {who:<14} {much:6.0f}  strongest {worst[who][0]:.1f} at {worst[who][3]} m, frame {worst[who][1]}, column {worst[who][2] % (W // B)}, row {worst[who][2] // (W // B)} from above")
