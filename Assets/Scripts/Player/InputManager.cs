using System;
using UnityEngine;

namespace CoinRushVR
{
    /// <summary>
    /// 输入抽象层。灰盒原型阶段用键盘验证手感；
    /// 真机阶段在此接入 PICO 手柄（左摇杆左右/上/下，A/X 跳跃备选，B/Y 滑铲备选，菜单键暂停），
    /// 事件签名保持不变，PlayerController 无需修改。
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public event Action<int> OnMoveLane;
        public event Action OnJump;
        public event Action OnSlide;
        public event Action OnPause;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) OnMoveLane?.Invoke(-1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) OnMoveLane?.Invoke(1);
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) OnJump?.Invoke();
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.DownArrow)) OnSlide?.Invoke();
            if (Input.GetKeyDown(KeyCode.Escape)) OnPause?.Invoke();
        }
    }
}
