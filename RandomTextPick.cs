using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class RandomTextPicker : MonoBehaviour
{
    [Header("自定义文本列表")]
    [TextArea(2, 5)]
    public List<string> textPool = new List<string>();

    private TMP_Text tmp;
    private List<string> remainingTexts;

    void Start()
    {
        tmp = GetComponent<TMP_Text>();
        ResetPool();
        ShowRandomText();
   

    }

    /// <summary>
    /// 显示一个随机文本
    /// </summary>
    public void ShowRandomText()
    {
        if (remainingTexts.Count == 0)
        {
            ResetPool(); // 全部显示过后重置
        }

        int index = Random.Range(0, remainingTexts.Count);
        string selected = remainingTexts[index];
        remainingTexts.RemoveAt(index);

        tmp.text = selected;
    }

    /// <summary>
    /// 重置未显示文本池
    /// </summary>
    private void ResetPool()
    {
        remainingTexts = new List<string>(textPool);
    }
}
