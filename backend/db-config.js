// 数据库与服务器配置。根据你的本机 MySQL 设置修改这里。
module.exports = {
  // MySQL 连接
  db: {
    host: '127.0.0.1',
    port: 3306,
    user: 'root',
    password: '123456',   // ← 改成你本机 MySQL 的 root 密码
    database: 'swallow_run',
    allowPublicKeyRetrieval: true, // MySQL 8 默认 caching_sha2_password 认证需要
    waitForConnections: true,
    connectionLimit: 10
  },
  // HTTP 服务端口
  port: 3000,
  // 本机 PC 演示：Unity 编辑器访问 http://127.0.0.1:3000
  // 若以后要在 PICO 真机 / 局域网访问，把 Unity 里的服务器地址改成 http://<你的电脑局域网IP>:3000
};
