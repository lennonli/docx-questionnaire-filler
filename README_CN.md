# docx-questionnaire-filler

> 依据录音转写内容，自动填充访谈或调查问卷 DOCX 文件。

## 功能简介

本工具旨在自动化填充访谈调查问卷 Word 文档的繁琐过程：

- **读取** 包含编号问题（如 1, 2, 3... 或 13a, 13b...）的 DOCX 问卷。
- **映射** 将每个问题与转写文本中的相应回复进行匹配。
- **填充** 在保留原始格式和问题文本的基础上填充回复内容。
- **处理边界情况**：自动处理缺失回复（插入新段落）、多段落回复以及子问题。

特别针对尽职调查、合规访谈和审计工作流程中常见的中文问卷进行了优化。

## 功能特性

- 📝 **保留格式** — 绝不改动原始的问题文本、样式或字体。
- 🔍 **结构诊断** — 导出段落索引，帮助快速理解文档布局。
- 🗂️ **灵活映射** — 使用 JSON 映射文件实现精准的问题-回复配对。
- ➕ **自动插入** — 当原文档无回复位置时，自动在问题下方插入新段落。
- 📑 **多段回复支持** — 支持一个问题对应多个回复段落的情况。
- 🔄 **逆序处理** — 从后往前处理插入操作，有效防止索引偏移。

## 环境要求

- [.NET 8+ SDK](https://dotnet.microsoft.com/download) (用于运行填充工具)
- 或者 `python3` + `python-docx` (仅用于结构诊断的备选方案)

## 快速上手

### 1. 初始化设置

```bash
bash scripts/setup.sh
```

### 2. 诊断文档结构

```bash
bash scripts/diagnose.sh questionnaire.docx > structure.txt
```

该命令会输出每个段落及其对应的索引，方便你构建准确的映射：

```
Total paragraphs: 180

[0] 访谈提纲
[1] 
[21] 1、请您介绍一下您在贵公司担任的职务？
[22] 回复：...
```

### 3. 创建映射文件

参考诊断输出，创建 `mapping.json`：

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

### 4. 填充回复

```bash
dotnet run --project scripts/dotnet/QuestionnaireFiller -- \
  --input questionnaire.docx \
  --output questionnaire_filled.docx \
  --mapping mapping.json
```

### 5. 验证结果

```bash
bash scripts/diagnose.sh questionnaire_filled.docx | grep "回复：" | wc -l
```

## 工作流程

```
诊断 (DIAGNOSE) → 分析 (ANALYZE) → 映射 (MAP) → 更新 (UPDATE) → 验证 (VERIFY)
      │               │              │             │              │
      │               │              │             │              └── 确认所有问题完整无误
      │               │              │             └── 应用更新和插入 (逆序执行)
      │               │              └── 创建精准的映射文件 mapping.json
      │               └── 识别问题-回复对及边界情况
      └── 导出所有段落内容及其索引
```

## 目录结构

```
docx-questionnaire-filler/
├── SKILL.md                          # Skill 定义
├── README.md                         # 英文说明文档
├── README_CN.md                      # 中文说明文档
├── scripts/
│   ├── diagnose.sh                   # 段落结构诊断脚本
│   ├── setup.sh                      # 环境配置脚本
│   └── dotnet/
│       └── QuestionnaireFiller/
│           ├── Program.cs            # 核心填充逻辑 (C#/.NET)
│           └── QuestionnaireFiller.csproj
└── examples/
    └── sample_mapping.json           # 映射文件示例
```

## 边界情况处理

| 情况 | 检测方式 | 执行动作 |
|------|-----------|--------|
| 无现有回复位置 | `reply_exists: false` | 在问题段落后插入新段落 |
| 多个回复段落 | `reply_indices: [n, n+1]` | 更新所有指定的多个段落 |
| 子问题 (13a–f) | 匹配 `[a-f]\.` 模式 | 共享父级问题的回复内容 |
| 空回复段落 | 文本为空或仅含空格 | 视为无现有回复，执行插入 |

## 使用建议

✅ **推荐使用场景：**
- 拥有部分填充或待填充的 DOCX 访谈问卷。
- 拥有录音转写的详细回复内容。
- 需要严格保持原始问题的完整性和格式。
- 需要在回复前统一添加“回复：”前缀。

❌ **不推荐使用场景：**
- 问卷采用了复杂的表格结构进行问答。
- 问题和回复之间缺乏清晰的层级结构。
- 需要修改问题本身的措辞。

## 局限性

- 需要通过诊断脚本手动建立映射关系。
- 目前主要针对中文文档进行了优化。
- 暂不支持表格、图片、页眉或页脚的特殊处理。
- 暂不支持自动从转写全文中提取回复（需手动分配）。

## 开源协议

MIT
