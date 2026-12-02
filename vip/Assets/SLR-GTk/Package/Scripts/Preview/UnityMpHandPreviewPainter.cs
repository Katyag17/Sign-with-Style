using System;
using Mediapipe.Tasks.Vision.HandLandmarker;
using UnityEngine;
using UnityEngine.UI;

namespace Preview {
    public enum PainterMode {
        ImageOnly = 0,
        SkeletonOnly = 1,
        ImageAndSkeleton = 2
    }
    
    public class UnityMpHandPreviewPainter: MonoBehaviour 
    {
        public PainterMode painterMode = PainterMode.ImageAndSkeleton;

        [SerializeField]
        private RawImage screen;

        [SerializeField] private bool preserveAR = false;

        private RenderTexture _rt;

        private const int LandmarkCount = 21;
        private readonly object _landmarkLock = new object();
        private Vector4[] _landmarkPoints;
        private Texture2D _image;
        private bool _freeOnUse;
        
        public bool Visible { get; private set; }
        
        private Material _graphMaterial;
        public float pointRadius = 1f;
        public float strokeWidth = 0.005f;
        public Color pointColor = Color.red;
        public Color lineColor = Color.blue;

        private static readonly int LandmarksPresent = Shader.PropertyToID("_LandmarksPresent");
        private static readonly int PointColor = Shader.PropertyToID("_PointColor");
        private static readonly int LineColor = Shader.PropertyToID("_LineColor");
        private static readonly int Radius = Shader.PropertyToID("_Radius");
        private static readonly int Points = Shader.PropertyToID("_Points");
        private static readonly int StrokeWidth = Shader.PropertyToID("_StrokeWidth");
        private static readonly int AspectRatio = Shader.PropertyToID("_AspectRatio");
        private static readonly int DrawingMode = Shader.PropertyToID("_DrawingMode");

        private void Awake() {
            _graphMaterial = new Material(Shader.Find("Nana/HandLandmarkAnnotator"));
        }

        public void Hide() {
            Visible = false;
        }
        
        public void Show() {
            Visible = true;
        }
        
        
        public void UpdateLandmarks(HandLandmarkerResult? result) {
            // MediaPipe can reuse its result lists after the callback returns.
            // Keep an owned snapshot instead of reading those lists in Update.
            Vector4[] points = null;
            if (result.HasValue && result.Value.handLandmarks != null &&
                result.Value.handLandmarks.Count > 0) {
                var landmarks = result.Value.handLandmarks[0].landmarks;
                if (landmarks != null && landmarks.Count == LandmarkCount) {
                    points = new Vector4[LandmarkCount];
                    for (int i = 0; i < LandmarkCount; i++) {
                        var landmark = landmarks[i];
                        points[i] = new Vector4(landmark.x, landmark.y, 0f, 0f);
                    }
                }
            }

            lock (_landmarkLock) {
                _landmarkPoints = points;
            }
        }
        
        public void UpdateImage(Texture2D image, bool freeOnUse = true) {
            if (_freeOnUse) CustomTextureManager.ScheduleDeletion(_image);
            _image = image;
            _freeOnUse = freeOnUse;
        }
        
        void Update() {
            if (!Visible) {
                screen.enabled = false;
            }
            else {
                if (!screen.enabled) {
                    screen.enabled = true;
                }
                if (_image) {
                    if (!_rt || _image.width != _rt.width || _image.height != _rt.height) {
                        if (_rt) CustomTextureManager.DeleteNow(_rt);
                        _rt = new RenderTexture(_image.width, _image.height, 0);
                        _rt.Create();
                        screen.texture = _rt;
                    } 
                    Vector4[] points;
                    lock (_landmarkLock) {
                        points = _landmarkPoints;
                    }
                    if (points != null) {
                        _graphMaterial.SetInt(LandmarksPresent, 1);
                        _graphMaterial.SetFloat(Radius, pointRadius);
                        _graphMaterial.SetVectorArray(Points, points);
                        _graphMaterial.SetFloat(StrokeWidth, strokeWidth);
                        _graphMaterial.SetColor(PointColor, pointColor);
                        _graphMaterial.SetColor(LineColor, lineColor);
                    }
                    else {
                        _graphMaterial.SetInt(LandmarksPresent, 0);
                    }
                    _graphMaterial.SetFloat(AspectRatio, !preserveAR ? 1.0f * _image.width / _image.height : 1.0f);
                    _graphMaterial.SetInt(DrawingMode, (int) painterMode);

                    Graphics.Blit(_image, _rt, _graphMaterial);
                }
            }
        }

        private void FixedUpdate() {
            CustomTextureManager.DeleteTextures();
        }

        private void OnDisable() {
            CustomTextureManager.DeleteTextures();
        }
    }
}