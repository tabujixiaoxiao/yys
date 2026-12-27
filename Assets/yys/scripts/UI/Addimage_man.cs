// ´Ó²å»­Êı×éÑ¡È¡Ò»ÕÅÍ¼Æ¬ÏÔÊ¾ÔÚ½çÃæÉÏ¡£
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Addimage_man : MonoBehaviour
{
    // æ­£åœ¨æ˜¾ç¤ºçš„å›¾ç‰‡ç»„ä»¶ã€‚
    public Image curimage;
    // åˆ‡æ¢æ˜¾ç¤ºæ—¶å¯ç”¨çš„å›¾ç‰‡é›†åˆã€‚
    public Sprite[] sprs; // Ëæ»úÇĞ»»Ê±Ê¹ÓÃµÄ²å»­Êı×é¡£
    // å½“å‰æ˜¾ç¤ºæˆ–å¤„ç†åˆ°çš„åºå·ã€‚
    int curturn;
    // ´ÓË÷Òı 1 ¿ªÊ¼Ëæ»úÑ¡Ôñ²å»­£¬¸³¸øµ±Ç° Image¡£
    void Awake()
    {
        // xï¼šå½“å‰ç‚¹çš„æ¨ªå‘åˆ†é‡ã€‚
        int x=Random.Range(1,sprs.Length);
        curturn = x;
        curimage.sprite = sprs[curturn];
    }

    // µ±Ç°Ã»ÓĞÖğÖ¡ÇĞÍ¼Âß¼­£¬²å»­Ö»ÔÚ Awake ÖĞÉèÖÃ¡£
    void Update()
    {
        
    }
}
