# 游戏智能NPC项目

题目：基于大语言模型与RAG的射击游戏智能NPC对话系统设计与实现。

本分支提供可供Unity联调的本地FastAPI模拟服务。当前使用固定问答，不需要模型密钥。后续接入本地知识检索和在线大模型。

## 运行模拟服务

在项目根目录打开PowerShell。新电脑首次使用时，先安装Python3.12并执行：

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
```

本机已完成T01，直接启动即可：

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

[共享样例](contracts/examples/)包含7组请求和预期响应。联调时按[接口协议](docs/03-接口协议.md)使用固定问法，其他问题统一返回未知。序列化格式见[OpenAPI](contracts/openapi.json)。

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

截至2026-12-14，T01～T03已完成：环境、模拟接口、契约样例与自动检查。使用Python3.12.6，直接依赖见[requirements.txt](requirements.txt)。当前协议为v0.1草案，待同伴确认。

工作分支为`LLM-RAG`。尚未接入真实模型、知识库或Unity场景。

完整AI服务按约120～180小时估算；最小演示约40～60小时。具体安排见进度文档，时间不是已完成工作量。

## 下一步

T04：与同伴核对首批游戏设定，整理为带来源的知识条目并建立本地向量检索。

后续每次指导只推进一小组任务，按“目标→操作→检查→记录”进行。功能完成且通过检查后，再更新进度。

## 文档约定

英文与汉字之间不加空格；代码保留语法需要的空格。设计调整先更新对应文档，开发状态统一记录在进度文档。本分支共享团队需要的设计文档，内部写作记录保留在本地。
