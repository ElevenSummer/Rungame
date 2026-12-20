# 燕子快跑 · 后端服务（MySQL）

玩家账号、成绩、排行榜数据统一存 **本机 MySQL**。Unity 不直连数据库，而是通过 HTTP 调用本服务。

## 一、环境

- Node.js 18+（本机已装 v22）
- MySQL（本机已装 MySQL Server 8.3，3306 端口在监听）

## 二、首次配置

1. 打开 `db-config.js`，确认 `db.password` 是本机 MySQL 的 root 密码（当前已填 `123456`）。
   - 若密码不同，改成你的实际密码即可。
2. 初始化数据库（建库 + 建表，只需一次）：

```bash
cd backend
npm install
npm run init-db
```

看到三行 `[OK]` 即成功：`swallow_run` 库、`users` 表、`runs` 表。

## 三、启动服务

```bash
npm start
```

看到 `[OK] 燕子快跑后端已启动: http://127.0.0.1:3000` 即为成功。**演示期间保持这个窗口开着。**

## 四、Unity 侧配置

1. 场景里 `NetworkClient` 对象（运行时自动创建）的 `Server Base Url` 默认是 `http://127.0.0.1:3000`。
   - 本机编辑器演示：不用改。
   - PICO 真机 / 局域网：改成 `http://<你电脑的局域网IP>:3000`，并给 3000 端口放行防火墙。
2. 现在注册/登录/提交成绩/排行榜全部走后端。断网时会显示"离线：显示本机记录"，不崩溃。

## 五、接口一览

| 方法 | 路径 | 说明 |
|---|---|---|
| GET | `/api/health` | 健康检查（数据库是否连通） |
| POST | `/api/register` | 注册：`{studentId, userName, password}` |
| POST | `/api/login` | 登录：`{studentId, password}` → 返回 userName |
| POST | `/api/submit` | 上报成绩：`{studentId, meters, seconds, clientRunId}`（按 runId 去重） |
| GET | `/api/leaderboard` | 排行榜：每人只取最佳米数，降序 |

## 六、数据表

- `users`：`student_id`(主键,学号)、`user_name`、`pwd_hash`(bcrypt)
- `runs`：`id`、`student_id`、`meters`、`seconds`、`client_run_id`(唯一,去重)、`created_at`

排行榜查询用窗口函数 `ROW_NUMBER()` 按学号分区取最佳米数（同米数取用时短），避免 MySQL 8 的 `only_full_group_by` 报错。

## 七、常见排查

- **后端启动报数据库连不上**：确认 MySQL 服务已启动、`db-config.js` 密码正确。
- **Unity 登录转圈/失败**：确认后端窗口开着；看 Console 的 `[NetworkClient]` 日志。
- **改了 `server.js` 没生效**：停掉后端（Ctrl+C）再 `npm start`。
