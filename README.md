# JakePine Odin Tools

Inspector extensions for [Odin Inspector](https://odininspector.com/) (Sirenix). Unity 2021+ / C# 9+.

---

## Plugins

- **[OdinBatch](OdinBatch/README.md)** — propagate Odin/Unity inspector attributes across members using `BatchBegin` / `BatchEnd` markers in source.
- **[OdinAutoTooltip](OdinAutoTooltip/README.md)** — apply `TooltipAttribute` from XML `/// <summary>` doc comments.
- **[RangeWithOverride](RangeWithOverride/)** — float/int sliders whose number fields allow values outside the slider bounds. Use `[RangeWithOverride(0f, 1f)]`, or pass `allowOverride: false` for normal clamping. No `OdinSource` dependency.
- **[ForwardToMembers](ForwardToMembers/README.md)** — forward an attribute from a field or property to named child members, including nested paths.

See the source-based plugins' READMEs for installation details, examples, and options.

---

### What to keep

| Folder | Required? |
|---|---|
| **OdinSource** | **Yes** — if you use OdinBatch or OdinAutoTooltip |
| **OdinBatch** | No — delete if you do not need batch attributes |
| **OdinAutoTooltip** | No — delete if you do not need auto-tooltips |
| **RangeWithOverride** | No — omit if you do not need overridable sliders |
| **ForwardToMembers** | No — omit if you do not need named-member forwarding |

If you use **OdinBatch** or **OdinAutoTooltip**, leave **OdinSource** in place. These two plugins share one source-line cache through `OdinSourceFileHelper`.

---

## Folder structure

Copy the entire `JakePineOdinTools` folder into your project (for example `Assets/Plugins/JakePineOdinTools`):

```
JakePineOdinTools/
├── LICENSE.txt
├── README.md                    ← you are here
├── OdinSource/                  ← required — shared source parsing + cache
│   ├── README.md
│   └── Editor/
│       └── OdinSourceFileHelper.cs
├── OdinBatch/                   ← optional — batch attribute propagation
│   ├── README.md
│   ├── Runtime/
│   └── Editor/
├── OdinAutoTooltip/             ← optional — XML summary → tooltips
│   ├── README.md
│   └── Editor/
├── RangeWithOverride/           ← optional — overridable numeric sliders
│   ├── Runtime/
│   └── Editor/
└── ForwardToMembers/            ← optional — named-member attribute forwarding
    ├── Runtime/
    └── Editor/
```
---

## Requirements

- Unity Editor
- Odin Inspector (for **OdinBatch**, **OdinAutoTooltip**, **RangeWithOverride**, and **ForwardToMembers**; **OdinSource** has no Odin dependency)
