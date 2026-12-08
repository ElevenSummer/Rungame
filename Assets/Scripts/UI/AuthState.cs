using System;

namespace CoinRushVR
{
    /// <summary>
    /// 登录状态：只有登录成功后才通知 GameFlow 开始本局。
    /// 静态状态在场景重载（按 R 重开）后保留，不需要重复登录。
    /// </summary>
    public static class AuthState
    {
        public static bool IsLoggedIn { get; private set; }

        /// <summary>当前登录学号，结算时用于写入排行榜。</summary>
        public static string CurrentStudentId { get; private set; }

        public static event Action LoggedIn;

        /// <summary>玩家在「开始游戏」页点击按钮时触发，通知 GameFlow 开跑。</summary>
        public static event Action RunStartRequested;

        public static void RequestStartRun()
        {
            RunStartRequested?.Invoke();
        }

        public static void Login(string studentId = null)
        {
            if (IsLoggedIn) return;
            IsLoggedIn = true;
            CurrentStudentId = studentId;
            LoggedIn?.Invoke();
        }

        public static void Logout()
        {
            IsLoggedIn = false;
            CurrentStudentId = null;
        }
    }
}
