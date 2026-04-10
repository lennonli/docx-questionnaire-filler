---
name: docx-questionnaire-filler
description: |
  Fill interview/questionnaire DOCX files with replies from audio transcripts.
  Automates mapping questions to answers, handling missing replies, multi-paragraph
  replies, and sub-questions while preserving all original formatting.
---

# Skill: docx-questionnaire-filler

Fill interview/questionnaire DOCX files with replies from transcripts.

## Overview

This skill automates filling questionnaire/interview documents where:
- Questions are numbered (1, 2, 3... or 13a, 13b...)
- Each question has a reply paragraph below it
- Replies need to be updated with full text from audio transcripts
- Some questions may have NO existing reply (need insertion)
- Some questions have MULTIPLE reply paragraphs
- Sub-questions exist (13a, 13b, etc.) that share the parent's reply

## When to Use

**Use this skill when:**
- You have a questionnaire DOCX with partial/short replies
- You have an audio transcript DOCX with expanded answers
- You want to preserve all questions unchanged
- You need to add "回复：" prefix to all replies

**Do NOT use this skill when:**
- The document uses complex tables for Q&A (use table-specific tool instead)
- The questions/replies are in different sections without clear structure
- You need to change question wording (this skill only updates replies)

---

## Workflow

```
1. DIAGNOSE → Dump all paragraphs with indices and content
2. ANALYZE → Identify question-reply pairs and edge cases
3. MAP → Create verified index-to-reply mapping
4. UPDATE → Apply changes (updates + inserts)
5. VERIFY → Confirm all 55 questions intact, all replies filled
```

---

## CLI Usage

```bash
# Step 1: Diagnose document structure
bash scripts/diagnose.sh input_questionnaire.docx > structure_report.txt

# Step 2: Create mapping file manually based on diagnosis
# Edit mapping.yaml with your verified indices

# Step 3: Fill replies
dotnet run --project scripts/dotnet/QuestionnaireFiller -- \
  --input input_questionnaire.docx \
  --output output_questionnaire.docx \
  --mapping mapping.yaml \
  --transcript transcript.docx
```

---

## File Structure

```
docx-questionnaire-filler/
├── scripts/
│   ├── diagnose.sh           # Dump paragraph structure
│   ├── env_check.sh          # Environment verification
│   └── dotnet/
│       └── QuestionnaireFiller/
│           ├── Program.cs    # Main logic
│           └── QuestionnaireFiller.csproj
├── examples/
│   ├── sample_mapping.yaml   # Example mapping format
│   └── sample_transcript.txt # Example transcript data
└── README.md
```

---

## Mapping File Format (YAML)

```yaml
# Each question entry
questions:
  - id: "Q1"
    question_index: 21        # Paragraph index of question text
    reply_index: 22           # Paragraph index of existing reply (null if needs insertion)
    reply_exists: true        # True if reply exists, false if needs insert
    reply_spans: []           # If multiple paragraphs, e.g., [22, 23]
    
  - id: "Q7"
    question_index: 34
    reply_index: 35
    reply_exists: true
    reply_spans: [35, 36]     # Two reply paragraphs
    
  - id: "Q2"
    question_index: 23
    reply_index: null         # No existing reply
    reply_exists: false
    reply_spans: []

# Reply content for each question
replies:
  Q1: "回复：我是创始人之一，公司2017年成立..."
  Q2: "回复：本次为现场访谈..."
  Q7: 
    - "回复：2018/2019年开始合作..."
    - "回复：合作期间没有中断..."
```

---

## Transcript Data Format

The transcript can be provided as:
1. **JSON file**: `{ "Q1": "reply text", "Q2": "reply text", ... }`
2. **Markdown file**: Key-value pairs with `Q1:` prefix
3. **Direct string**: Single JSON object passed via command line

Example JSON:
```json
{
  "Q1": "回复：我是创始人之一，公司2017年成立...",
  "Q2": "回复：本次为现场访谈..."
}
```

---

## Critical Rules

### 1. Index Stability
When inserting new paragraphs:
- **ALWAYS** process in REVERSE order (highest index first)
- This prevents earlier inserts from invalidating later indices

### 2. Preserve Formatting
- Copy paragraph style from source to destination
- Preserve run-level formatting (bold, italic, font size)
- Don't strip inline styles unless explicitly requested

### 3. Handle Edge Cases
| Case | Detection | Action |
|------|-----------|--------|
| No reply exists | `reply_exists: false` | Insert new paragraph after question |
| Multiple reply paragraphs | `reply_spans: [n, n+1, ...]` | Update all spans |
| Sub-questions (13a-f) | Check for `[a-f]\.` pattern | Share parent's reply |
| Empty reply paragraph | Text is empty or whitespace | Treat as no reply |

### 4. Validation
After filling:
- Verify all 55 questions are present and unchanged
- Verify all replies start with "回复："
- Verify paragraph count increased by number of inserts
- Run diff to confirm only reply paragraphs changed

---

## Debugging Tips

### Diagnosing Issues

```bash
# Show first 50 paragraphs with indices
bash scripts/diagnose.sh input.docx | head -100

# Find specific question by text grep
bash scripts/diagnose.sh input.docx | grep "贵公司担任的职务"

# Count total paragraphs
bash scripts/diagnose.sh input.docx | wc -l
```

### Common Errors

| Error | Cause | Fix |
|-------|-------|-----|
| Wrong reply updated | Using wrong paragraph index | Re-run diagnose, verify indices |
| Missing reply | reply_exists not set correctly | Check for empty paragraphs |
| Index drift | Inserts processed in wrong order | Always sort reverse before executing |
| Corrupted structure | Inserted at wrong position | Double-check question_index + 1 |

---

## Integration with Other Skills

### With minimax-docx
Use minimax-docx for:
- Creating initial questionnaire template
- Applying company branding/templates
- Validating final document structure

Use docx-questionnaire-filler for:
- Filling reply content
- Handling edge cases (missing replies, multi-paragraph)

### With yt-search-download
If transcript comes from YouTube:
1. Download video/subtitles with yt-search-download
2. Convert to text using transcription service
3. Map key points to questionnaire structure
4. Feed into docx-questionnaire-filler

---

## Example Session

```bash
# 1. Prepare inputs
cp /path/to/questionnaire_template.docx ./K448_Questionnaire.docx
cp /path/to/transcript.docx ./transcript.docx

# 2. Diagnose structure
bash scripts/diagnose.sh K448_Questionnaire.docx > structure_diagnosis.txt
cat structure_diagnosis.txt

# 3. Create mapping (based on diagnosis output)
cat > mapping.yaml << 'EOF'
questions:
  - id: "Q1"
    question_index: 21
    reply_index: 22
    reply_exists: true
replies:
  Q1: "回复：我是创始人之一，公司2017年成立..."
EOF

# 4. Fill replies
dotnet run --project scripts/dotnet/QuestionnaireFiller -- \
  --input K448_Questionnaire.docx \
  --output K448_Questionnaire_Filled.docx \
  --mapping mapping.yaml

# 5. Verify
bash scripts/diagnose.sh K448_Questionnaire_Filled.docx | grep "回复：" | wc -l
# Should show 55 (or more if some have multiple paragraphs)
```

---

## Limitations

1. **No automatic transcript parsing**: You must manually map transcript content to questions
2. **Requires manual mapping**: Document structure must be diagnosed and mapped first
3. **Single language**: Currently optimized for Chinese documents
4. **No complex layouts**: Tables, images, headers/footers not handled specially

---

## Future Enhancements

- [ ] Auto-detect question numbers using regex patterns
- [ ] Parse transcript and suggest reply mappings
- [ ] Support for Word bookmarks/content controls
- [ ] Batch processing of multiple questionnaires
- [ ] Diff visualization showing old vs new replies
