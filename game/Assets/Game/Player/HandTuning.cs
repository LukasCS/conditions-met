namespace CM.Player
{
    /// All numbers of the hands and of moving over the land (DESIGN.md 5.2, 4.2, 13).
    /// Distances are real metres, speeds real metres per second. None of them was tried in a headset yet.
    /// The two snap values of 5.2 (0.06 m at the fingers, 3 degrees with the ray) belong to CM.Battle, which finds the units.
    public static class HandTuning
    {
        // Pinch, 0..1
        public const float PinchClose = 0.75f, PinchOpen = 0.45f;
        public const float PinchFullDistance = 0.015f, PinchZeroDistance = 0.060f;     // between the tips of thumb and index finger

        // Fist and open hand. Curl of a finger: 0 = straight, 1 = rolled in.
        public const float FistClose = 0.70f, FistOpen = 0.45f;
        public const float FistIndexCurl = 0.72f;           // below this a closed hand is a pinch, not a fist
        public const float FlatCurl = 0.21f;                // all four fingers below this = open palm (50 degrees of bend in all)
        public const float FullCurl = 240f;                 // degrees: knuckle, middle and end joint of a closed fist together

        // Wind
        public const float WindSpeed = 1.1f, WindTime = 0.08f, WindPalmAngle = 40f, WindReady = 0.20f;
        public const float WindSteepest = 65f;              // a pat on the ground is no wind
        public const float WindRest = 0.5f;                 // slower than this before the next throw
        public const float ReadyMemory = 0.15f;             // the hand tracking may lose the open palm for this long in a fast push

        // Meteor
        public const float MeteorSpeed = 1.2f, MeteorTime = 0.04f, MeteorAngle = 45f, MeteorLift = 0.05f, MeteorReady = 0.15f;

        // Palm up and palm down
        public const float PalmUpAngle = 40f, PalmDownAngle = 35f;
        public const float HealStill = 0.15f, HealMoves = 0.35f, HealTime = 0.5f;
        public const float SweepTime = 0.15f, SweepDistance = 0.05f;
        public const float ClearReady = 0.2f, ClearTime = 0.5f;
        public const float BuildPalmTime = 0.25f, BuildPalmFaceAngle = 65f;

        // What each people does with the hands (PeopleGestures.cs). "Near" and "above" are real metres over the ground of the valley.
        public const float StampSpeed = 0.8f, StampAngle = 40f, StampTime = 0.05f, StampReady = 0.08f;
        public const float StampStop = 0.35f, StampBrake = 0.14f, StampNear = 0.20f;       // it must stop within this time, this near to the ground
        public const float FingerCurl = 0.24f, FingerOthers = 0.50f;                       // index finger straighter, all others more rolled in
        public const float FingerNear = 0.12f, FingerTime = 0.12f, FingerFarTime = 0.45f, FingerMemory = 0.12f;
        public const float PullSpeed = 0.9f, PullTime = 0.04f, PullAngle = 40f, PullRise = 0.09f, PullAside = 0.14f, PullWithin = 2.0f;
        public const float ThrowSpeed = 1.2f, ThrowHeld = 0.15f, ThrowMemory = 0.09f, ThrowDown = 35f;   // setting something down fast is no throw
        public const float SeedFull = 0.12f, SeedOver = 60f, RubStroke = 0.006f, RubPause = 0.35f;
        public const int RubStrokes = 3;
        public const float BannerOver = -0.02f, BannerUnder = -0.14f, BannerTime = 0.40f, BannerSpeed = 0.6f;   // over the eyes
        public const float ReachNear = 0.50f;               // a hand lower than this over the ground means the ground below it, a higher one what it points at

        public const float NearHead = 0.10f;                // gestures nearer to the headset do not count
        public const float LostHand = 0.35f;
        public const float Jump = 12f;                      // faster than this is a tracking error

        // Buttons and sticks
        public const float SkipHold = 1.5f, ShortPress = 0.25f, MenuPress = 0.5f;
        public const float StickOn = 0.7f, StickOff = 0.35f;
        public const float WristButtonTouch = 0.018f, WristButtonFree = 0.035f;

        // Moving over the land
        public const float VignetteSpeed = 0.4f, VignetteFullSpeed = 1.2f, VignetteAmount = 0.35f;
        public const float BothHandsTogether = 0.35f;       // both pinches must begin within this time to pull the land
        public const float PullJump = 0.15f;                // a hand that moves this far in one frame is a tracking error
        public const float LandMargin = 60f;                // the head stays within the play area plus this, world metres
        public const float BlinkOut = 0.15f, BlinkIn = 0.15f;
        public const float AwayTime = 1f;                   // headset off or lost for this long = pause
    }
}
