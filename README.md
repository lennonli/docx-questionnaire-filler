# docx-questionnaire-filler

> Automatically fill interview/questionnaire DOCX files with replies from audio transcripts.

## What It Does

This skill automates the tedious process of filling questionnaire/interview Word documents:

- **Reads** a DOCX questionnaire with numbered questions (1, 2, 3… or 13a, 13b…)
- **Maps** each question to its corresponding reply from a transcript
- **Fills** reply content while preserving all original formatting and question text
- **Handles edge cases**: missing replies (auto-inserts), multi-paragraph replies, sub-questions

Designed for Chinese-language questionnaires commonly used in due diligence, compliance interviews, and audit workflows.

## Features

- 📝 **Preserve formatting** — question text, styles, fonts are never touched
- 🔍 **Structure diagnosis** — dump paragraph indices to understand document layout
- 🗂️ **Flexible mapping** — JSON mapping file for precise question-to-reply pairing
- ➕ **Auto-insert** — new reply paragraphs are created when none exist
- 📑 **Multi-paragraph replies** — supports questions with multiple reply paragraphs
- 🔄 **Reverse-order processing** — inserts are processed from bottom to top to prevent index drift

## Prerequisites

- [.NET 8+ SDK](https://dotnet.microsoft.com/download) (for the QuestionnaireFiller tool)
- OR `python3` + `python-docx` (fallback for diagnosis only)

## Quick Start

### 1. Setup

```bash
bash scripts/setup.sh
```

### 2. Diagnose document structure

```bash
bash scripts/diagnose.sh questionnaire.docx > structure.txt
```

This outputs every paragraph with its index, so you can build an accurate mapping:

```
Total paragraphs: 180

[0] 访谈提纲
[1] 
[21] 1、请您介绍一下您在贵公司担任的职务？
[22] 回复：...
```

### 3. Create mapping file

Based on the diagnosis output, create a `mapping.json`:

```json
{
  "questions": [
    {
      "id": "Q1",
      "question_index": 21,
      "reply_exists": true,
      "reply_indices": [22]
    },
    {
      "id": "Q2",
      "question_index": 23,
      "reply_exists": false,
      "reply_indices": []
    }
  ],
  "replies": {
    "Q1": "回复：我是创始人之一，公司2017年成立...",
    "Q2": "回复：本次为现场访谈..."
  }
}
```

### 4. Fill replies

```bash
dotnet run --project scripts/dotnet/QuestionnaireFiller -- \
  --input questionnaire.docx \
  --output questionnaire_filled.docx \
  --mapping mapping.json
```

### 5. Verify

```bash
bash scripts/diagnose.sh questionnaire_filled.docx | grep "回复：" | wc -l
```

## Workflow

```
DIAGNOSE → ANALYZE → MAP → UPDATE → VERIFY
    │          │        │       │        │
    │          │        │       │        └── confirm all questions intact
    │          │        │       └── apply updates + inserts (reverse order)
    │          │        └── create index-to-reply mapping.json
    │          └── identify question-reply pairs & edge cases
    └── dump all paragraphs with indices
```

## File Structure

```
docx-questionnaire-filler/
├── SKILL.md                          # Skill definition
├── README.md                         # This file
├── scripts/
│   ├── diagnose.sh                   # Dump paragraph structure
│   ├── setup.sh                      # Environment setup
│   └── dotnet/
│       └── QuestionnaireFiller/
│           ├── Program.cs            # Main filling logic (C#/.NET)
│           └── QuestionnaireFiller.csproj
└── examples/
    └── sample_mapping.json           # Example mapping format
```

## Edge Cases Handled

| Case | Detection | Action |
|------|-----------|--------|
| No reply exists | `reply_exists: false` | Insert new paragraph after question |
| Multiple reply paragraphs | `reply_indices: [n, n+1]` | Update all specified paragraphs |
| Sub-questions (13a–f) | `[a-f]\.` pattern | Share parent's reply |
| Empty reply paragraph | Text is empty/whitespace | Treat as no reply |

## When to Use

✅ **Use this skill when:**
- You have a questionnaire DOCX with partial/short replies
- You have an audio transcript with expanded answers
- You need to preserve all questions unchanged
- You need "回复：" prefix on all replies

❌ **Do NOT use when:**
- The document uses complex tables for Q&A
- Questions/replies lack clear structure
- You need to change question wording

## Limitations

- Requires manual mapping — document structure must be diagnosed first
- Currently optimized for Chinese-language documents
- Does not handle tables, images, or headers/footers
- No automatic transcript parsing (yet)

## License

MIT
