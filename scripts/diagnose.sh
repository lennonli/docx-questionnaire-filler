#!/bin/bash

# Diagnose DOCX structure - dump all paragraphs with indices
# Usage: diagnose.sh <input.docx>

if [ $# -lt 1 ]; then
    echo "Usage: $0 <questionnaire.docx>"
    exit 1
fi

INPUT="$1"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

dotnet run --project "$SCRIPT_DIR/dotnet/QuestionnaireFiller" --diagnose "$INPUT" 2>/dev/null || \
python3 << 'PYTHON_SCRIPT'
import sys
try:
    from docx import Document
except ImportError:
    print("Error: python-docx not installed. Install with: pip install python-docx")
    sys.exit(1)

if len(sys.argv) < 2:
    print("Usage: diagnose.py <docx_file>")
    sys.exit(1)

doc_path = sys.argv[1]
try:
    doc = Document(doc_path)
    print(f"Total paragraphs: {len(doc.paragraphs)}\n")
    
    for i, para in enumerate(doc.paragraphs):
        text = para.text.strip()
        if text:
            display = text[:120] + "..." if len(text) > 120 else text
            print(f"[{i}] {display}")
except Exception as e:
    print(f"Error reading {doc_path}: {e}")
    sys.exit(1)
PYTHON_SCRIPT
