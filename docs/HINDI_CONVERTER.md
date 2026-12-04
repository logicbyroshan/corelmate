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

| Source ↓ / Destination → | Unicode Devanagari | Kruti Dev 010 | DevLys 010 | Shree Dev 0714 | Shree Lipi (Classic V4/V6) | Chanakya | Abbasi (Standard) | Abbasi Akshar | Abbasi (Symbol PUA) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Unicode Devanagari** | — | **Verified** | **Verified** | **Verified** | **Verified** | **Verified** | **Partial** | **Partial** | **Unsupported** |
| **English (Type in Hindi / Phonetic)** | **Verified** | **Verified** | **Verified** | **Verified** | **Verified** | **Verified** | **Partial** | **Partial** | **Unsupported** |
| **Kruti Dev 010** | **Verified** | — | **Verified** | **Verified** | **Verified** | **Verified** | **Partial** | **Partial** | **Unsupported** |
| **DevLys 010** | **Verified** | **Verified** | — | **Verified** | **Verified** | **Verified** | **Partial** | **Partial** | **Unsupported** |
| **Shree Dev 0714** | **Verified** | **Verified** | **Verified** | — | **Verified** | **Verified** | **Partial** | **Partial** | **Unsupported** |
| **Shree Lipi (Classic V4/V6)** | **Verified** | **Verified** | **Verified** | **Verified** | — | **Verified** | **Partial** | **Partial** | **Unsupported** |
| **Chanakya** | **Verified** | **Verified** | **Verified** | **Verified** | **Verified** | — | **Partial** | **Partial** | **Unsupported** |
| **Abbasi (Standard / Chanakya New)** | **Partial** | **Partial** | **Partial** | **Partial** | **Partial** | **Partial** | — | **Partial** | **Unsupported** |
| **Abbasi Akshar (Devanagari Digits)** | **Partial** | **Partial** | **Partial** | **Partial** | **Partial** | **Partial** | **Partial** | — | **Unsupported** |
| **Abbasi (Symbol PUA 0xF020–0xF0FF)** | **Unsupported** | **Unsupported** | **Unsupported** | **Unsupported** | **Unsupported** | **Unsupported** | **Unsupported** | **Unsupported** | — |

### Verification Notes
- **Kruti Dev 010 & DevLys 010**: Empirically verified against installed `Kruti Dev 010.ttf` and `DevLys 010.ttf` (190/190 codepoints identical). Note: ASCII `:` (`0x3A`) in Kruti Dev renders `रू`; colon `:` maps to `%` (`0x25`, shared with visarga `ः`) and is explicitly flagged as ambiguous.
- **Shree Dev 0714 vs Shree Lipi Classic**: Independently verified and separated (`Shree Dev 0714` uses `{` for short-`ि`, `o` for `े`, `n` for `प`, `~` for `ब`; `Shree Lipi Classic` uses `n` for short-`ि`, `{` for `े`, `[` for `प`, `]` for `ब`).
- **Chanakya**: Verified bidirectional mapping including CP1252 C1 half-consonant slots (`0x81`=ख्, `0x8D`=फ्, `0x8F`=भ्, `0x90`=म्), pre-base `ç` (`ि`), and post-cluster `ü` (reph).
- **Abbasi Standard / Chanakya New (Partial)**: Empirically verified against installed `Abbasi Chanakya New Normal.TTF` & `Abbasi Bhaskar 2 Normal.TTF`. Lacks CP1252 `0x82–0x9F` alt-codes (Devanagari digits `०–९` and `दृ`/`न्न्` are preserved verbatim and flagged in the conversion report rather than emitting broken glyphs).
- **Abbasi Akshar (Partial)**: Empirically verified against installed `Abbasi Akshar Bold.TTF`. ASCII `0–9` natively represent Devanagari digits `०–९` and `(` represents `ः`; lacks `0x82–0x9F` and `0xF1–0xFF` conjunct slots.
- **Abbasi Symbol PUA Variants (Unsupported)**: Older symbol-encoded Abbasi fonts (`Abbasi 715/728/970/986`, `Abbasi Chanakaya Bold`) store glyphs in Windows Symbol PUA (`U+F020–U+F0FF`). CorelMate detects and safely blocks these to avoid garbled Hindi.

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
