using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;
using TMPro;

public class CameraCapture : MonoBehaviour
{
    [Header("UI References")]
    public RawImage preview;                 // RawImage_Preview
    public AspectRatioFitter previewFitter;  // RawImage_Preview에 붙인 컴포넌트
    public Button takeButton;                // Btn_Take
    public Button saveButton;                // Btn_Save
    public TMP_Text statusText;              // Txt_Status (선택)

    private WebCamTexture camTex;
    private Texture2D lastPhoto;

    IEnumerator Start()
    {
        // 1) 카메라 권한
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            Permission.RequestUserPermission(Permission.Camera);
        while (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            yield return null;

        // 2) 후면 카메라 선택
        var devices = WebCamTexture.devices;
        string camName = null;
        for (int i = 0; i < devices.Length; i++)
        {
            if (!devices[i].isFrontFacing) { camName = devices[i].name; break; }
        }
        if (string.IsNullOrEmpty(camName) && devices.Length > 0)
            camName = devices[0].name;

        // 3) 프리뷰 시작 (해상도/프레임 원하는 값으로)
        camTex = new WebCamTexture(camName, 1280, 720, 30);
        preview.texture = camTex;
        camTex.Play();

        // 4) 버튼 이벤트 연결
        takeButton.onClick.AddListener(TakePhoto);
        saveButton.onClick.AddListener(SavePhoto);

        SetStatus("📷 카메라 준비 완료");
    }

    void Update()
    {
        if (camTex == null || !camTex.isPlaying) return;
        if (!camTex.didUpdateThisFrame) return;

        // 회전/미러/비율 보정
        UpdatePreviewLayout();
    }

    void UpdatePreviewLayout()
    {
        // 비율(가로/세로)
        if (previewFitter != null && camTex.width > 16) // 일부 기기 초기값 16,16 방지
        {
            float ratio = (float)camTex.width / camTex.height;
            previewFitter.aspectRatio = ratio;
        }

        // 회전 보정
        preview.rectTransform.localEulerAngles = new Vector3(0, 0, -camTex.videoRotationAngle);

        // 세로 반전 여부
        var mirrorY = camTex.videoVerticallyMirrored ? -1f : 1f;
        preview.uvRect = new Rect(0, mirrorY < 0 ? 1 : 0, 1, mirrorY);
    }

    void TakePhoto()
    {
        if (camTex == null) return;

        lastPhoto = new Texture2D(camTex.width, camTex.height, TextureFormat.RGB24, false);
        lastPhoto.SetPixels(camTex.GetPixels());
        lastPhoto.Apply();
        SetStatus("📸 촬영 완료 (아직 미저장)");
    }

    void SavePhoto()
    {
        if (lastPhoto == null)
        {
            SetStatus("먼저 촬영하세요.");
            return;
        }

        byte[] bytes = lastPhoto.EncodeToJPG(95);
        string filename = $"photo_{System.DateTime.Now:yyyyMMdd_HHmmss}.jpg";
        string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
        System.IO.File.WriteAllBytes(path, bytes);

        SetStatus($"✅ 저장됨: {path}\n(갤러리 노출은 플러그인 사용 권장)");
    }

    void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        Debug.Log(msg);
    }

    void OnDestroy()
    {
        if (camTex != null) camTex.Stop();
    }
}
