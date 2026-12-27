// 从编辑器菜单打开灵印配置场景。
using UnityEditor;
using UnityEditor.SceneManagement;

public static class LingyinTools
{
    // 菜单项把编辑器操作绑定到下面的静态方法，直接打开配置场景，不经过游戏内的过渡页。
    [MenuItem("YYS/Lingyin/Open Config Scene %&l")]
    public static void OpenConfigScene()
    {
        EditorSceneManager.OpenScene("Assets/yys/scenes/lingyin_scenes.unity");
    }
}
