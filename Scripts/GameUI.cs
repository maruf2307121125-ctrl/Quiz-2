using UnityEngine;
using UnityEngine.UI;

// Canvas-এর লেখাগুলো এই স্ক্রিপ্ট দিয়ে নিয়ন্ত্রণ হয়।
// Hierarchy -> "GameUI Canvas" সিলেক্ট করে লেখা, রং, সাইজ, জায়গা সব বদলাতে পারবে।
public class GameUI : MonoBehaviour
{
    [Header("Time")]
    public Text timeText;
    public string timeLabel = "Time  ";                  // সময়ের আগের লেখা
    public Color hurryColor = new Color(0.85f, 0.1f, 0.1f); // শেষ ১০ সেকেন্ডের রং

    [Header("Result")]
    public GameObject resultGroup;
    public GameObject winText;      // "YOU WIN!" (লেখা সরাসরি Text component থেকে বদলাও)
    public GameObject loseText;     // "GAME OVER"
    public Text reasonText;
    public GameObject nextLevelText;
    public string winMessage = "You reached the flag!";
    public string hitMessage = "You hit an obstacle!";
    public string timeUpMessage = "Time is up!";

    Color normalTimeColor;
    bool colorSaved;

    void Awake() { SaveColor(); }

    void SaveColor()
    {
        if (colorSaved || timeText == null) return;
        normalTimeColor = timeText.color;
        colorSaved = true;
    }

    public void SetTime(float secondsLeft, bool enabled, bool hurry)
    {
        if (timeText == null) return;
        SaveColor();
        timeText.gameObject.SetActive(enabled);
        if (!enabled) return;
        int secs = Mathf.CeilToInt(secondsLeft);
        timeText.text = timeLabel + string.Format("{0:00}:{1:00}", secs / 60, secs % 60);
        timeText.color = hurry ? hurryColor : normalTimeColor;
    }

    public void HideResult()
    {
        if (resultGroup) resultGroup.SetActive(false);
    }

    public void ShowResult(bool won, bool timeUp)
    {
        if (resultGroup) resultGroup.SetActive(true);
        if (winText) winText.SetActive(won);
        if (loseText) loseText.SetActive(!won);
        if (reasonText) reasonText.text = won ? winMessage : (timeUp ? timeUpMessage : hitMessage);
        if (nextLevelText)
            nextLevelText.SetActive(won && PuzzleGame.Instance != null && PuzzleGame.Instance.levelNumber < 3);
    }
}
