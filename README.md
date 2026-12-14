# 游戏智能NPC项目

题目：基于大语言模型与RAG的射击游戏智能NPC对话系统设计与实现。

Unity只访问本机FastAPI。默认`mock`使用固定问答，无需密钥；`live`先用本地BGE和Chroma检索，再通过OpenAI兼容中转站的Responses接口生成回答。

## 运行模拟服务

在项目根目录打开PowerShell。新电脑首次使用时，先安装Python3.12并执行：

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
```

装好依赖后启动：

```powershell
.\.venv\Scripts\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 8000
```

保持窗口开启。浏览器打开[健康检查](http://127.0.0.1:8000/health)，看到`{"status":"ok"}`即表示启动成功。[接口页面](http://127.0.0.1:8000/docs)可查看字段和试发请求。按Ctrl+C停止服务。

## 试一次问答

在同一目录打开第二个PowerShell窗口，发送随仓库提供的请求：

```powershell
Invoke-RestMethod -Method Post -Uri 'http://127.0.0.1:8000/chat' -ContentType 'application/json; charset=utf-8' -InFile '.\contracts\examples\knowledge.request.json' | ConvertTo-Json -Depth 5
```

预期回答为“A区仓库设有补给点。”，`sources`含`kb_001`，`actions`为空。把文件名换成`give.request.json`可查看动作提议。服务本身不修改Unity状态。

[共享样例](contracts/examples/)包含7组固定问答和异常场景。字段见[接口协议](docs/03-接口协议.md)和[OpenAPI](contracts/openapi.json)。

## 试用军需官陆峥

打开[接口页面](http://127.0.0.1:8000/docs)，展开`POST /chat`，点`Try it out`，粘贴[示例请求](contracts/examples/knowledge.request.json)的完整内容。只改`question`，点`Execute`，看返回的`answer`和`sources`。

| mock试问 | 预期表现 |
|---|---|
| 教官好。 | 直接询问玩家遇到的问题 |
| 你有什么爱好？ | 聊旧明信片和营地速写 |
| 怎么打开对话面板？ | 分步说明操作和成功标志，引用`kb_016` |
| 背包按哪个键打开？ | 没有准确键位，提示玩家核对 |

修改[角色配置](config/npcs.json)后按Ctrl+C停止服务，再执行启动命令。`style`控制在线回答的口吻，`teaching`控制教学方式，`hobbies`填写爱好。`mock`不会自动改写台词，改风格时可同步修改开场白`greeting`、演示教学`lesson`和资料不足时的答复`unknown`。只改人设不用重建索引。

## 接入中转站

1. 首次使用检索时，在项目目录安装依赖、建立索引。本机已建好，换电脑或更新[知识条目](data/knowledge.jsonl)后按需执行。首次建库需下载模型，也可将完整模型放在`models/bge-small-zh-v1.5/`。

```powershell
.\.venv\Scripts\python.exe -m pip install -r requirements-rag.txt
.\.venv\Scripts\python.exe -m scripts.build_index
```

2. 打开项目根目录下的`.env`。如果没有此文件，复制[配置模板](.env.example)并将副本改名为`.env`。按中转站文档填写：

```dotenv
LLM_MODE=live
OPENAI_BASE_URL=https://relay.example.com/v1
OPENAI_API_KEY=替换为中转站密钥
LLM_MODEL=替换为中转站提供的模型ID
```

3. 重启服务，试问“怎么翻以前的聊天记录？”。核对回答是否提到向上滚动，且`sources`含`kb_017`。再问“背包按哪个键打开？”，检查是否避免编造键位。

示例域名需替换为实际地址。SDK会在地址后追加`/responses`，中转站和模型需要支持[Responses结构化输出](https://developers.openai.com/api/docs/guides/structured-outputs)。在线请求会把人设、问题、当前游戏状态和检索片段发往中转站，并可能消耗额度。密钥只填本地`.env`。切回`LLM_MODE=mock`并重启即可离线联调。

## 运行接口检查

```powershell
.\.venv\Scripts\python.exe -m pytest -q
```

测试直接调用应用，无需先启动Uvicorn。推送或提交PR后可在[GitHub Actions](https://github.com/Cuthbert5335/-RAG-NPC-/actions)查看远程检查。

## 先看哪里

| 顺序 | 文档 | 用途 |
|---|---|---|
| 1 | [需求说明](docs/01-需求说明.md) | 确定做什么、谁负责、怎样算完成 |
| 2 | [技术设计](docs/02-技术设计.md) | 了解工具、模块和数据流 |
| 3 | [接口协议草案](docs/03-接口协议.md) | 与同伴核对请求、回答和动作 |
| 4 | [开发步骤与进度](docs/04-开发步骤与进度.md) | 按任务编号逐步操作和记录结果 |
| 5 | [GitHub协作规范](docs/05-GitHub协作规范.md) | 提交代码及检查接口兼容性 |
| 6 | [论文与实验计划](docs/06-论文与实验计划.md) | 提前准备论文需要的证据 |

## 当前状态

截至2026-12-14，`LLM-RAG`分支已验证本地检索、模拟中转站和7组接口样例。30条演示资料待同伴核对，真实中转站和Unity场景待联调。当前协议为v0.2.0草案。

完整AI服务按约120～180小时估算；最小演示约40～60小时。具体安排见进度文档，时间不是已完成工作量。

## 文档约定

英文与汉字之间不加空格；代码保留语法需要的空格。设计调整先更新对应文档，开发状态统一记录在进度文档。本分支共享团队需要的设计文档，内部写作记录保留在本地。
