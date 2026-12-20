// 初始化数据库：创建 swallow_run 库与 users / runs 两张表。
// 运行：npm run init-db  （需先在本机装好 MySQL 并确认 db-config.js 的账号密码正确）
const mysql = require('mysql2/promise');
const config = require('./db-config');

async function main() {
  const { database, ...connCfg } = config.db;
  const conn = await mysql.createConnection(connCfg);
  try {
    await conn.query(`CREATE DATABASE IF NOT EXISTS \`${database}\` DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci`);
    console.log(`[OK] 数据库 ${database} 已就绪`);
    await conn.query(`USE \`${database}\``);

    await conn.query(`
      CREATE TABLE IF NOT EXISTS users (
        student_id  VARCHAR(32)  NOT NULL COMMENT '学号(登录账号)',
        user_name   VARCHAR(64)  NOT NULL COMMENT '用户名(排行榜展示)',
        pwd_hash    VARCHAR(100) NOT NULL COMMENT 'bcrypt 密码哈希',
        created_at  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
        PRIMARY KEY (student_id)
      ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='玩家账号表'
    `);
    console.log('[OK] users 表已就绪');

    await conn.query(`
      CREATE TABLE IF NOT EXISTS runs (
        id            BIGINT       NOT NULL AUTO_INCREMENT,
        student_id    VARCHAR(32)  NOT NULL COMMENT '学号',
        meters        INT          NOT NULL COMMENT '本局米数(向下取整)',
        seconds       FLOAT        NOT NULL COMMENT '本局用时(秒)',
        client_run_id VARCHAR(64)  NOT NULL COMMENT '客户端生成的对局ID(去重)',
        created_at    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
        PRIMARY KEY (id),
        UNIQUE KEY uk_client_run (client_run_id),
        KEY idx_student_meters (student_id, meters)
      ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='对局成绩表'
    `);
    console.log('[OK] runs 表已就绪');
    console.log('\n数据库初始化完成。现在运行 npm start 启动后端。');
  } finally {
    await conn.end();
  }
}

main().catch(err => {
  console.error('[FAIL] 数据库初始化失败：', err.message);
  console.error('请检查：1) MySQL 是否已启动  2) db-config.js 里的 user/password 是否正确');
  process.exit(1);
});
