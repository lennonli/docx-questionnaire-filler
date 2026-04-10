#!/bin/bash

# Setup script for docx-questionnaire-filler

echo "Setting up docx-questionnaire-filler..."

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

# Install .NET dependencies if needed
cd "$SCRIPT_DIR/dotnet/QuestionnaireFiller"
dotnet restore > /dev/null 2>&1

# Make diagnostic script executable
chmod +x "$SCRIPT_DIR/diagnose.sh"

echo "Setup complete!"
echo ""
echo "Usage:"
echo "  # Diagnose document structure"
echo "  bash scripts/diagnose.sh input.docx > structure.txt"
echo ""
echo "  # Create mapping.json based on diagnosis"
echo "  # Then run:"
echo "  dotnet run --project scripts/dotnet/QuestionnaireFiller \\"
echo "    --input questionnaire.docx \\"
echo "    --output filled.docx \\"
echo "    --mapping mapping.json"
