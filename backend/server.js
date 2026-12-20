// 燕子快跑后端 API：账号注册/登录 + 成绩上报 + 排行榜
// 技术栈：Node.js + Express + MySQL(mysql2) + bcryptjs
// 启动：npm start   （首次需先 npm run init-db 建表）
const express = require('express');
const cors = require('cors');
const mysql = require('mysql2/promise');
const bcrypt = require('bcryptjs');
const config = require('./db-config');

const app = express();
app.use(cors());
app.use(express.json({ limit: '64kb' }));

const pool = mysql.createPool(config.db);

// 统一响应
const ok = (res, data) => res.json(Object.assign({ ok: true }, data));
const fail = (res, msg, code = 200) => res.status(code).json({ ok: false, msg });

// 健康检查
app.get('/api/health', async (req, res) => {
  try {
    await pool.query('SELECT 1');
    ok(res, { status: 'up', db: 'connected' });
  } catch (e) {
    fail(res, '数据库未连接：' + e.message);
  }
});

// 注册：学号唯一，用户名 + bcrypt 密码
app.post('/api/register', async (req, res) => {
  const studentId = String(req.body.studentId || '').trim();
  const userName = String(req.body.userName || '').trim();
  const password = String(req.body.password || '');
  if (!studentId || !userName || !password) return fail(res, '参数不完整');
  if (password.length < 6) return fail(res, '密码至少 6 位');
  if (studentId.length > 32 || userName.length > 64) return fail(res, '学号或用户名过长');
  try {
    const [dup] = await pool.query('SELECT student_id FROM users WHERE student_id=?', [studentId]);
    if (dup.length) return fail(res, '该学号已注册，请直接登录');
    const hash = await bcrypt.hash(password, 10);
    await pool.query('INSERT INTO users(student_id,user_name,pwd_hash) VALUES(?,?,?)', [studentId, userName, hash]);
    ok(res, { msg: '注册成功' });
  } catch (e) {
    fail(res, '注册失败：' + e.message);
  }
});

// 登录：校验学号 + bcrypt 密码，返回用户名与当前最高纪录
app.post('/api/login', async (req, res) => {
  const studentId = String(req.body.studentId || '').trim();
  const password = String(req.body.password || '');
  if (!studentId || !password) return fail(res, '请输入学号和密码');
  try {
    const [rows] = await pool.query('SELECT user_name,pwd_hash FROM users WHERE student_id=?', [studentId]);
    if (!rows.length) return fail(res, '该学号未注册，请先注册');
    const matched = await bcrypt.compare(password, rows[0].pwd_hash);
    if (!matched) return fail(res, '密码错误');
    const [best] = await pool.query('SELECT MAX(meters) AS meters FROM runs WHERE student_id=?', [studentId]);
    ok(res, { msg: '登录成功', userName: rows[0].user_name, bestMeters: best[0].meters || 0 });
  } catch (e) {
    fail(res, '登录失败：' + e.message);
  }
});

// 上报成绩：按 client_run_id 去重；每条对局都入库，排行榜只取每人最佳
app.post('/api/submit', async (req, res) => {
  const studentId = String(req.body.studentId || '').trim();
  const meters = Math.max(0, Math.floor(Number(req.body.meters) || 0));
  const seconds = Math.max(0, Number(req.body.seconds) || 0);
  const clientRunId = String(req.body.clientRunId || '').trim();
  if (!studentId || !clientRunId) return fail(res, '参数不完整');
  try {
    const [user] = await pool.query('SELECT student_id FROM users WHERE student_id=?', [studentId]);
    if (!user.length) return fail(res, '该学号未注册');
    // INSERT IGNORE：重复提交同一个 client_run_id 不会重复入库
    await pool.query(
      'INSERT IGNORE INTO runs(student_id,meters,seconds,client_run_id) VALUES(?,?,?,?)',
      [studentId, meters, seconds, clientRunId]
    );
    const [best] = await pool.query('SELECT MAX(meters) AS meters FROM runs WHERE student_id=?', [studentId]);
    ok(res, { msg: '成绩已上报', bestMeters: best[0].meters || 0, meters });
  } catch (e) {
    fail(res, '上报失败：' + e.message);
  }
});

// 排行榜：每个学号只保留最佳米数（同米数取用时更短），按米数降序
app.get('/api/leaderboard', async (req, res) => {
  try {
    // 每个学号取最佳米数（同米数取用时更短），用窗口函数避免 only_full_group_by 报错
    const [rows] = await pool.query(`
      SELECT studentId, userName, meters, seconds, recordTime
      FROM (
        SELECT r.student_id AS studentId, u.user_name AS userName,
               r.meters AS meters, r.seconds AS seconds,
               DATE_FORMAT(r.created_at, '%Y-%m-%d %H:%i') AS recordTime,
               ROW_NUMBER() OVER (
                 PARTITION BY r.student_id
                 ORDER BY r.meters DESC, r.seconds ASC, r.id DESC
               ) AS rn
        FROM runs r
        JOIN users u ON u.student_id = r.student_id
      ) t
      WHERE t.rn = 1
      ORDER BY meters DESC, seconds ASC
      LIMIT 100
    `);
    ok(res, { entries: rows });
  } catch (e) {
    fail(res, '读取排行榜失败：' + e.message);
  }
});

const server = app.listen(config.port, () => {
  console.log(`[OK] 燕子快跑后端已启动: http://127.0.0.1:${config.port}`);
  console.log('接口: /api/health  /api/register  /api/login  /api/submit  /api/leaderboard');
});
module.exports = server;
