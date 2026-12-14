# 安全问题报告

涉及未经授权的文件访问、插件越权、凭据泄露或恶意数据文件的问题，请通过 GeoPreviewer「设置 → 关于作者」中的微信公众号 **旺财的另一个大脑** 私信作者。在第一条消息中注明 GeoPreviewer、安全问题、受影响版本和简短影响说明，商定接收样例的方式后再传递材料。

请勿把可触发问题的数据、访问密钥、带签名的底图地址、真实项目路径或未脱敏日志放进公开 Issue、讨论或 Pull Request。复现时优先使用合成数据。普通崩溃、格式显示与功能建议可使用[公开反馈表](https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose)。

## 使用插件与 AI 客户端

- 安装前确认来源、版本及请求的权限。可执行的 Python 或 .NET 扩展需逐项核对，更新后重新按摘要授权。
- 只为确实需要的插件开放 MCP 调用。连接当前窗口后，工具操作会影响这个工作区，用完关闭连接。
- 截图、字段值和坐标可能包含敏感信息。将工作交给外部模型前，先检查客户端配置及数据共享权限。

## Reporting privately

For a security issue, contact the author privately through the WeChat account **旺财的另一个大脑** listed under Settings → About the author. Mention the affected version and impact first. Arrange a private way to transfer any sample. Keep confidential data, tokens and reproducing files out of public issues and pull requests.
