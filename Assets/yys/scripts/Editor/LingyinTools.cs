// 从编辑器菜单打开灵印配置场景。
using UnityEditor;
using UnityEditor.SceneManagement;

public static class LingyinTools
{
    [MenuItem("YYS/Lingyin/Open Config Scene %&l")]
    public static void OpenConfigScene()
    {
        EditorSceneManager.OpenScene("Assets/yys/scenes/lingyin_scenes.unity");
    }
}
