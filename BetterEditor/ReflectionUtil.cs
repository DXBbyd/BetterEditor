using System;
using System.Collections.Generic;
using System.Reflection;
using ADOFAI;
using GDMiniJSON;
using UnityEngine;

namespace BetterEditor
{
    internal static class ReflectionUtil
    {
        private static FieldInfo _unsavedField;
        private static System.Reflection.PropertyInfo _unsavedProp;

        /// <summary>读取 scnEditor 是否有未保存修改（private 字段 _unsavedChanges）。</summary>
        public static bool IsUnsaved(scnEditor editor)
        {
            if (editor == null) return false;
            try
            {
                if (_unsavedField == null)
                    _unsavedField = typeof(scnEditor).GetField("_unsavedChanges", BindingFlags.Instance | BindingFlags.NonPublic);
                object v = _unsavedField?.GetValue(editor);
                return v is bool b && b;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>设置未保存标志（通过 private 属性 unsavedChanges，以触发编辑器刷新标题）。</summary>
        public static void SetUnsaved(scnEditor editor, bool value)
        {
            if (editor == null) return;
            try
            {
                if (_unsavedProp == null)
                    _unsavedProp = typeof(scnEditor).GetProperty("unsavedChanges", BindingFlags.Instance | BindingFlags.NonPublic);
                if (_unsavedProp != null && _unsavedProp.CanWrite)
                    _unsavedProp.SetValue(editor, value, null);
                else
                {
                    if (_unsavedField == null)
                        _unsavedField = typeof(scnEditor).GetField("_unsavedChanges", BindingFlags.Instance | BindingFlags.NonPublic);
                    _unsavedField?.SetValue(editor, value);
                }
            }
            catch (Exception ex)
            {
                Main.Logger.Error("[LevelBackup] 设置未保存标志失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 把一份备份 JSON 内容恢复到当前编辑器（不改动 levelPath、不覆盖任何文件）。
        /// </summary>
        public static bool Restore(scnEditor editor, string jsonContent, out string message)
        {
            message = "";
            if (editor == null || editor.levelData == null)
            {
                message = "编辑器未就绪";
                return false;
            }
            if (string.IsNullOrEmpty(jsonContent))
            {
                message = "副本内容为空";
                return false;
            }

            try
            {
                // 1. 解析备份 JSON 为字典
                object parsed = Json.Deserialize(jsonContent);
                Dictionary<string, object> dict = parsed as Dictionary<string, object>;
                if (dict == null)
                {
                    message = "副本格式无法解析";
                    return false;
                }

                // 2. 解码到 levelData
                LoadResult status;
                editor.levelData.Decode(dict, out status);
                if (status != LoadResult.Successful)
                {
                    message = "副本加载失败: " + status;
                    return false;
                }

                // 3. 刷新编辑器显示（还原游戏加载成功后的副作用）
                try
                {
                    scnGame game = editor.customLevel;
                    if (game != null)
                    {
                        game.ReloadAssets(true, true);
                        game.ReloadSong(true);
                    }
                    editor.RemakePath(true, true);
                    editor.UpdateSongAndLevelSettings();
                    editor.UpdateDecorationObjects();
                }
                catch (Exception ex)
                {
                    Main.Logger.Warning("[LevelBackup] 恢复后刷新部分失败: " + ex.Message);
                }

                // 4. 内容已改变但没写回原文件，标记为未保存
                SetUnsaved(editor, true);

                message = "已恢复副本内容到编辑器";
                Main.Logger.Log("[LevelBackup] " + message);
                return true;
            }
            catch (Exception ex)
            {
                message = "恢复失败: " + ex.Message;
                Main.Logger.Error("[LevelBackup] " + message + "\n" + ex);
                return false;
            }
        }
    }
}
