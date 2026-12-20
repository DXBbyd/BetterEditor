using UnityEngine;

namespace BetterEditor
{
    /// <summary>合并后：备份模块的状态刷新由统一菜单接管。</summary>
    internal static class BackupUI
    {
        public static void EnsureCreated() { }
        public static void RequestRefresh() { }
        public static void SetStatus(string s) { PopupBehaviour.Notify(s); }
    }

    /// <summary>合并后：历史关卡模块的状态刷新由统一菜单接管。</summary>
    internal static class HistoryUI
    {
        public static void EnsureCreated() { }
        public static void RequestRefresh() { }
        public static void SetStatus(string s) { PopupBehaviour.Notify(s); }
    }
}
