# CorelMate — Universal Hindi Text Converter

Convert Hindi text between legacy DTP font encodings and modern Unicode Devanagari offline inside CorelDRAW without manually retyping.

## Accessing the Feature

Open **CorelMate → Hindi Text Converter...** from the main CorelDRAW navigation bar (immediately before **Help**).

The window stays modelessly attached to CorelDRAW so you can select single or multiple text objects, load them, preview conversions, apply safely, and undo without closing the tool.

---

## Architecture & Pipeline

Every conversion passes through a **canonical Unicode Devanagari intermediate representation** (`CorelMate.HindiConverter`):

```
Source Text
  → Identify Source Encoding (Manual or Confidence-Scored Auto Detect)
  → Single-Pass Longest-Match Decode
  → Visual-to-Logical Matra & Reph Reordering (short-ि, Reph र्)
  → Canonical Unicode Devanagari Normalization & Conjunct Canonicalization
  → Logical-to-Visual Reordering (for Legacy Destinations)
  → Single-Pass Longest-Match Encode
  → Loss-Aware Validation & Conversion Report
```

Legacy-to-legacy conversions (e.g., Kruti Dev 010 → Shree Dev 0714 or Chanakya → DevLys 010) **always** decode into canonical Unicode first and re-encode cleanly — never via ad-hoc byte substitution.

---

## Conversion Compatibility Matrix

CorelMate focuses strictly on the **5 verified Hindi systems** so mappings remain clean, predictable, and accurate:

| Source ↓ / Destination → | Unicode Hindi (Devanagari) | DevLys 010 | Shree Dev 0714 | Shree Lipi | Kruti Dev 010 |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Unicode Hindi (Devanagari)** | — | **Verified** | **Verified** | **Verified** | **Verified** |
| **DevLys 010** | **Verified** | — | **Verified** | **Verified** | **Verified** |
| **Shree Dev 0714** | **Verified** | **Verified** | — | **Verified** | **Verified** |
| **Shree Lipi** | **Verified** | **Verified** | **Verified** | — | **Verified** |
| **Kruti Dev 010** | **Verified** | **Verified** | **Verified** | **Verified** | — |

### Verification Notes
- **Kruti Dev 010 & DevLys 010**: Empirically verified against installed `Kruti Dev 010.ttf` and `DevLys 010.ttf` (190/190 codepoints identical) and visually inspected glyph-by-glyph (`£`=ख्र, `ð`=ठ्ठ, `ö`/`˜`=द्भ, `ó`=स्त्र, `ù`=द्म, `Üo`=श्व, `Üz`=श्र्, `¢`=े, `õ`/`›`=र्ैं). Note: ASCII `:` (`0x3A`) renders `रू`; colon `:` maps to `%` (`0x25`) with an ambiguity warning.
- **Shree Dev 0714 vs Shree Lipi**: Independently verified and kept strictly separate (`Shree Dev 0714` uses `{`/`[`/`p` for short-`ि`, `o` for `े`, `n` for `प`, `~` for `ब`, `H$`/`Ho$`/`Q—>`; `Shree Lipi` uses `n`/`p` for short-`ि`, `{` for `े`, `[` for `प`, `]` for `ब`, `H$`/`Q\u00AD`/`Am{`).
- **Auto Detect Preview Safety**: When legacy encodings overlap (such as Kruti Dev 010 and DevLys 010 on Remington input like `jks` → `रो`), the UI displays a live preview immediately with an ambiguity hint and asks confirmation before overwriting CorelDRAW text objects.

---

## Working with CorelDRAW Text Objects

1. Select one or more Hindi text objects (Artistic or Paragraph text, including inside groups) in CorelDRAW.
2. Click **Load Selected Text** in the Hindi Text Converter window.
   - Single selection: loads text and suggests the matching profile from the active CorelDRAW font name.
   - Multiple selection: supports mixed source fonts across objects; each object is validated and converted independently.
3. Choose **Destination Format** and **Destination Font** (a green **Installed** or amber **Not Installed** badge shows whether the target font is present on your PC).
4. Click **Convert** to inspect the output and loss-awareness report.
5. Click **Apply to Selected CorelDRAW Text**:
   - Displays a preview confirmation before modifying any object.
   - Wraps all edits in one atomic CorelDRAW CommandGroup (`Ctrl+Z` or click **Undo** in the window to revert immediately).
   - Preserves font size, bold, italic, color, alignment, spacing, position, and Artistic/Paragraph text type.
   - Locked or unsupported objects are skipped safely without deleting original text.

---

## Missing Font Guidance

CorelMate never modifies your Windows font installation automatically. If a chosen destination font shows **Not Installed**:
- Encoded output is still generated accurately and can be copied or applied.
- To render the font properly in CorelDRAW and the converter preview, install the corresponding `.ttf`/`.otf` file into Windows Fonts (`Right-click font file → Install for all users`), then reopen the converter.
