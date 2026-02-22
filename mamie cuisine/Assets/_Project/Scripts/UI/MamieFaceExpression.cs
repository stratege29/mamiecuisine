using UnityEngine;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Defines all available Mamie facial expressions
    /// </summary>
    public enum MamieExpression
    {
        Neutral,    // Default resting face
        Smile,      // Happy: eyebrows raised slightly, lips curved up, eyes slightly squinted
        Moue,       // Disappointed: eyebrows furrowed, lip corners down
        Surprise,   // Eyebrows very high, eyes wide, mouth open
        Anger,      // Eyebrows angled inward, jaw clenched
        Talking,    // Mouth animating open/close (handled by controller, not static)
        Dance       // Smile + slight head sway (sway handled by controller)
    }

    /// <summary>
    /// Stores per-part transform offsets for one expression.
    /// Position offset is in pixels relative to 512px sprite size.
    /// </summary>
    [System.Serializable]
    public struct FacePartPose
    {
        public Vector2 positionOffset;  // Pixel offset from default position
        public float rotation;           // Degrees
        public Vector2 scale;           // Multiplier (1,1 = default)

        public static FacePartPose Default => new FacePartPose
        {
            positionOffset = Vector2.zero,
            rotation = 0f,
            scale = Vector2.one
        };
    }

    /// <summary>
    /// Full expression definition = poses for all movable parts
    /// </summary>
    [System.Serializable]
    public struct MamieExpressionData
    {
        public FacePartPose eyebrowLeft;
        public FacePartPose eyebrowRight;
        public FacePartPose eyeLeft;
        public FacePartPose eyeRight;
        public FacePartPose pupilLeft;
        public FacePartPose pupilRight;
        public FacePartPose upperLip;
        public FacePartPose lowerLip;

        /// <summary>
        /// Returns a neutral expression with all parts at default positions
        /// </summary>
        public static MamieExpressionData Neutral => new MamieExpressionData
        {
            eyebrowLeft = FacePartPose.Default,
            eyebrowRight = FacePartPose.Default,
            eyeLeft = FacePartPose.Default,
            eyeRight = FacePartPose.Default,
            pupilLeft = FacePartPose.Default,
            pupilRight = FacePartPose.Default,
            upperLip = FacePartPose.Default,
            lowerLip = FacePartPose.Default
        };
    }

    /// <summary>
    /// Static helper that returns the expression data for each enum value.
    /// All values are tuned for 512px base sprite size.
    /// </summary>
    public static class MamieExpressionLibrary
    {
        public static MamieExpressionData GetExpression(MamieExpression expression)
        {
            switch (expression)
            {
                case MamieExpression.Neutral:
                    return MamieExpressionData.Neutral;

                case MamieExpression.Smile:
                    return new MamieExpressionData
                    {
                        eyebrowLeft = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 5f),
                            rotation = 0f,
                            scale = Vector2.one
                        },
                        eyebrowRight = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 5f),
                            rotation = 0f,
                            scale = Vector2.one
                        },
                        eyeLeft = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1f, 0.9f)
                        },
                        eyeRight = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1f, 0.9f)
                        },
                        pupilLeft = FacePartPose.Default,
                        pupilRight = FacePartPose.Default,
                        upperLip = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, -3f),
                            rotation = 3f,
                            scale = Vector2.one
                        },
                        lowerLip = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 3f),
                            rotation = -3f,
                            scale = Vector2.one
                        }
                    };

                case MamieExpression.Moue:
                    return new MamieExpressionData
                    {
                        eyebrowLeft = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, -5f),
                            rotation = 8f,
                            scale = Vector2.one
                        },
                        eyebrowRight = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, -5f),
                            rotation = -8f,
                            scale = Vector2.one
                        },
                        eyeLeft = FacePartPose.Default,
                        eyeRight = FacePartPose.Default,
                        pupilLeft = FacePartPose.Default,
                        pupilRight = FacePartPose.Default,
                        upperLip = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 2f),
                            rotation = 0f,
                            scale = Vector2.one
                        },
                        lowerLip = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, -2f),
                            rotation = 0f,
                            scale = Vector2.one
                        }
                    };

                case MamieExpression.Surprise:
                    return new MamieExpressionData
                    {
                        eyebrowLeft = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 12f),
                            rotation = 0f,
                            scale = Vector2.one
                        },
                        eyebrowRight = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 12f),
                            rotation = 0f,
                            scale = Vector2.one
                        },
                        eyeLeft = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1f, 1.15f)
                        },
                        eyeRight = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1f, 1.15f)
                        },
                        pupilLeft = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1.2f, 1.2f)
                        },
                        pupilRight = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1.2f, 1.2f)
                        },
                        upperLip = FacePartPose.Default,
                        lowerLip = new FacePartPose
                        {
                            positionOffset = new Vector2(0f, 8f),
                            rotation = 0f,
                            scale = new Vector2(1f, 1.3f)
                        }
                    };

                case MamieExpression.Anger:
                    return new MamieExpressionData
                    {
                        eyebrowLeft = new FacePartPose
                        {
                            positionOffset = new Vector2(-3f, -5f),
                            rotation = 12f,
                            scale = Vector2.one
                        },
                        eyebrowRight = new FacePartPose
                        {
                            positionOffset = new Vector2(3f, -5f),
                            rotation = -12f,
                            scale = Vector2.one
                        },
                        eyeLeft = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1f, 0.85f)
                        },
                        eyeRight = new FacePartPose
                        {
                            positionOffset = Vector2.zero,
                            rotation = 0f,
                            scale = new Vector2(1f, 0.85f)
                        },
                        pupilLeft = FacePartPose.Default,
                        pupilRight = FacePartPose.Default,
                        upperLip = FacePartPose.Default,
                        lowerLip = FacePartPose.Default
                    };

                case MamieExpression.Dance:
                    // Same as Smile - controller adds head sway animation
                    return GetExpression(MamieExpression.Smile);

                case MamieExpression.Talking:
                    // Same as Neutral - controller handles mouth open/close animation loop
                    return MamieExpressionData.Neutral;

                default:
                    return MamieExpressionData.Neutral;
            }
        }
    }
}
