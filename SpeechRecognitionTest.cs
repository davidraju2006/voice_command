using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

[System.Serializable]
public class VoiceCommand
{
    public string command;
    public string trigger;
}

[System.Serializable]
public class VoiceCommandList
{
    public VoiceCommand[] commands;
}

public class SpeechRecognitionTest : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private TMP_Dropdown micDropdown;
    [SerializeField] private Animator characterAnimator;

    private AudioClip clip;
    private string selectedMic;
    private string wavPath;
    private List<VoiceCommand> voiceCommands = new List<VoiceCommand>();

    void Start()
    {
        PopulateMicDropdown();
        startButton.onClick.AddListener(StartRec);
        stopButton.onClick.AddListener(StopRec);

        wavPath = Path.Combine(Application.persistentDataPath, "recorded.wav");
        LoadVoiceCommands();
    }

    void PopulateMicDropdown()
    {
        micDropdown.ClearOptions();
        var mics = new List<string>(Microphone.devices);
        micDropdown.AddOptions(mics);

        if (mics.Count > 0)
        {
            selectedMic = mics[0];
            micDropdown.onValueChanged.AddListener(index =>
            {
                selectedMic = mics[index];
            });
        }
        else
        {
            text.text = "No microphone found!";
            startButton.interactable = false;
        }
    }

    void LoadVoiceCommands()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>("VoiceCommandConfig");
        if (jsonFile != null)
        {
            string json = "{\"commands\":" + jsonFile.text + "}";
            VoiceCommandList config = JsonUtility.FromJson<VoiceCommandList>(json);
            voiceCommands = new List<VoiceCommand>(config.commands);
        }
        else
        {
            Debug.LogError("VoiceCommandConfig.json not found in Resources!");
        }
    }

    void StartRec()
    {
        clip = Microphone.Start(selectedMic, false, 10, 16000);
        text.text = $"Recording from: {selectedMic}";
    }

    void StopRec()
    {
        if (!Microphone.IsRecording(selectedMic)) return;
        Microphone.End(selectedMic);
        text.text = "Processing…";

        SavWav.Save(wavPath, clip);
        StartCoroutine(Upload(wavPath));
    }

    IEnumerator Upload(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        var form = new List<IMultipartFormSection>
        {
            new MultipartFormFileSection("audio", bytes, "clip.wav", "audio/wav")
        };

        using UnityWebRequest req = UnityWebRequest.Post("http://localhost:80r5i7u8ly00/transcribe", form);
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            Response r = JsonUtility.FromJson<Response>(req.downloadHandler.text);
            if (r.error == null)
            {
                text.text = $"You said:\n{r.transcription}";
                HandleVoiceCommand(r.transcription.ToLower());
            }
            else
            {
                text.text = $"Server error:\n{r.error}";
            }
        }
        else
        {
            text.text = "HTTP error: " + req.error;
        }
    }

    private void HandleVoiceCommand(string transcript)
    {
        string upperTranscript = transcript.ToUpper();

        foreach (var cmd in voiceCommands)
        {
            if (upperTranscript.Contains(cmd.command.ToUpper()))
            {
                characterAnimator.SetTrigger(cmd.trigger);
                Debug.Log($"Voice Command: {cmd.command} -> Trigger: {cmd.trigger}");
                return;
            }
        }
        Debug.Log("Voice Command: No match found.");
    }

    [System.Serializable]
    class Response
    {
        public string transcription;
        public string error;
    }
}
