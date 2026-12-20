using UnityEngine;

namespace NoraHospitalBird
{
    /// <summary>Konmuş (dinlenme) pozu: bütün yerdeki durumların ortak başlangıcı.</summary>
    public static class BirdRest
    {
        public static BirdPose Perched(Vector2 at) => new BirdPose
        {
            position = at, bodyAngle = 0f, crouch = 0f, neckOffset = Vector2.zero, headAngle = 0f,
            wingOpen = 0f, wingAngle = 71f, wingFan = 0f, wingLag = 0f, wingReach = 0.6f,
            legTuck = 0f, legReach = 0f, tailBend = -0.32f, tailSway = 0.02f, tailPhase = 0f,
            tasselAngle = 0f, breath = 0f, shadow = 1f
        };
    }
}
