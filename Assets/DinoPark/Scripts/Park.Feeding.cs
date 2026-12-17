using UnityEngine;
using static DinoPark.T3;

namespace DinoPark
{
    // Feeding: the animal turns, walks up to the visitor's hand, lowers its head, bites and chews.
    public partial class Park
    {
        class Feeding
        {
            public float start, duration, yaw, pitch, tilt, drop, whaleY;
            public Vector3 home, from, goal, staging, point, palm, axis;
            public float startYaw, turn, angle, backstep, route;
            public int steps;
            public float movePower, moveBeat, amount;
            public bool mealShown = true;
            public ModelVariant variant;
        }

        Feeding feeding;
        Transform offer;

        public bool IsFeeding => feeding != null;
        public string FeedMessage { get; private set; } = "";

        static readonly string[] OfferText = { "고기를 내밀어요", "잎사귀를 내밀어요", "크릴을 풀어 줘요", "잎사귀를 내밀어요" };

        // A copy of the right hand that can leave the first-person view and reach out in the world.
        void SetupOffer()
        {
            offer = Instantiate(hands[1].gameObject, meal.parent).transform;
            offer.name = "Offered hand";
            foreach (var t in offer.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = meal.gameObject.layer;
                if (t.name.EndsWith("Sleeve")) SetRot(t, Rx(Mathf.PI));
                if (t.TryGetComponent<Renderer>(out var r)) r.material.DisableKeyword("_VIEWMODEL");
            }
            offer.gameObject.SetActive(false);
        }

        public void ToggleFeed()
        {
            if (feeding != null) { EndFeed(); return; }
            if (BonesOn) return;
            CancelAction();
            var a = Current;
            var f = new Feeding { start = Time.time, home = camPos, yaw = yaw, pitch = pitch, variant = ActiveVariant };
            float h = f.home.y;
            Vector3 point;
            if (a.Wet)
            {
                f.tilt = FaceView ? .012f : -.198f;
                point = Rz(f.tilt) * (new Vector3(17.36f, -.39f, .25f) * a.scale);
                f.whaleY = h + .065f - point.y;
                point.y = h + .065f;
            }
            else
            {
                f.tilt = FaceView ? -.10f : a.id == Animal.Rex ? -.48f : -.36f;
                var bite = a.id == Animal.Titan ? new Vector3(1.71f, -.298f, .318f)
                    : a.id == Animal.Rex ? new Vector3(1.675f, -.354f, .323f) : new Vector3(1.69f, -.33f, .276f);
                var offset = Rz(f.tilt) * Vector3.Scale(bite, a.HeadScale);
                f.drop = a.headOrigin.y + offset.y - (h - .104f - a.position.y) / a.scale;
                point = (a.headOrigin + offset) * a.scale;
                point.y = h - .104f;
            }
            if (f.variant) { point = f.variant.mouth; point.y = h - .104f; }
            PlanApproach(f, a, point);
            int food = Index == Animal.Titan ? 1 : Index;
            for (int i = 0; i < foods.Length; i++) foods[i].SetActive(i == food);
            offer.gameObject.SetActive(true);
            hands[1].gameObject.SetActive(false);
            impact = 0;
            FeedMessage = "";
            feeding = f;
            Changed?.Invoke();
        }

        // Works out where the body must stand and face so that the mouth ends up at the palm.
        void PlanApproach(Feeding f, Animal a, Vector3 point)
        {
            bool wet = a.Wet;
            Vector3 eye = f.home, animal = a.position, rel = eye - animal;
            rel.y = 0;
            float side = wet ? 1.15f : a.id == Animal.Rex ? .84f : .72f, reach = wet ? 2.4f : .78f;
            var offset = point + new Vector3(Mathf.Sin(side), 0, Mathf.Cos(side)) * reach;
            offset.y = 0;
            float heading = Mathf.Atan2(offset.z, offset.x) - Mathf.Atan2(rel.z, rel.x);
            f.from = animal;
            f.startYaw = a.yaw;
            f.turn = AngleDelta(f.startYaw, heading);
            f.angle = heading + side;
            f.axis = new Vector3(Mathf.Sin(f.angle), 0, Mathf.Cos(f.angle));
            f.point = eye - f.axis * reach;
            f.point.y = eye.y + (wet ? .065f : -.104f);
            f.palm = eye - f.axis * (wet ? .64f : .707f);
            f.palm.y = eye.y - .104f;
            f.goal = eye - Ry(heading) * offset;
            f.goal.y = animal.y;
            float close = offset.magnitude - rel.magnitude;
            f.backstep = close > .65f ? Mathf.Min(2.6f, close * .47f + .45f) : 0;
            f.staging = f.goal - rel.normalized * f.backstep;
            f.route = Vector3.Distance(f.staging, animal) + f.backstep;
            f.duration = Mathf.Min(18, Mathf.Max(1.2f, Mathf.Abs(f.turn) * 2.1f + f.route / (wet ? 2.55f : a.id == Animal.Rex ? 1.22f : 1.1f) + .92f));
            f.steps = Mathf.Max(1, Mathf.RoundToInt(f.route / a.gaitLength + Mathf.Abs(f.turn) * .55f));
        }

        void EndFeed()
        {
            var f = feeding;
            if (f == null) return;
            feeding = null;
            var a = Current;
            a.ClearStride();
            a.bend = 0;
            a.bodyOffset = Vector3.zero;
            camPos = f.home;
            offer.gameObject.SetActive(false);
            hands[1].gameObject.SetActive(true);
            Changed?.Invoke();
        }

        void Approach(Feeding f, Animal a, float t)
        {
            float k = Mathf.Min(1, t / f.duration), turn = Smooth(k, 0, .57f), progress = Smooth(k, .06f, 1);
            float split = 1 - f.backstep / Mathf.Max(f.route, .001f), y = a.position.y;
            a.position = progress < split || split >= 1
                ? Vector3.Lerp(f.from, f.staging, progress / Mathf.Max(.001f, split))
                : Vector3.Lerp(f.staging, f.goal, (progress - split) / (1 - split));
            a.position.y = y;
            a.yaw = f.startYaw + turn * f.turn;
            float power = Smooth(k, 0, .13f) * (1 - Smooth(k, .84f, 1)) * Mathf.Min(1, (f.route + Mathf.Abs(f.turn)) / .55f);
            float phase = (progress * .68f + turn * .32f) * 2 * Mathf.PI * f.steps;
            f.movePower = power;
            f.moveBeat = phase;
            a.Stride(phase, power, (p, fore) => Footfall(p, fore, power));
            if (!a.Wet) a.bodyOffset = new Vector3(0, -power * .053f * Mathf.Cos(phase * 2 - .48f), 0);
        }

        // Turns the visitor's view from the approaching head to the food in their hand.
        void Watch(Feeding f, Animal a, float u, float down)
        {
            Vector3 head = (a.Wet ? new Vector3(16.8f, 0, .36f) : a.headOrigin + new Vector3(a.HeadScale.x * 1.2f, -f.drop * down, 0)) * a.scale;
            if (f.variant) { head = f.variant.mouth; head.y -= (head.y - f.home.y + .104f) * down; }
            head = YXZ(0, a.yaw, a.roll) * head + a.position;
            var diff = head - f.home;
            float len = Hypot(diff.x, diff.z), aim = Mathf.Atan2(-diff.x, -diff.z), focus = Smooth(u, -.36f, 2.76f);
            float follow = Mathf.Atan2(diff.y, Mathf.Max(.03f, len)) - .19f * (1 - focus);
            float intro = Smooth(u + f.duration, 0, Mathf.Min(.84f, f.duration * .68f));
            float current = f.yaw + AngleDelta(f.yaw, aim) * intro;
            yaw = current + AngleDelta(current, f.angle) * focus;
            float above = a.Wet ? 3.85f : f.variant ? f.variant.mouth.y - f.home.y + .104f : f.drop * a.scale;
            float end = .069f + .87f * Mathf.Atan2((1 - down) * above, a.Wet ? 2.4f : .78f);
            pitch = Mathf.Lerp(Mathf.Lerp(f.pitch, follow, intro), end, focus);
            camPos = f.home;
        }

        void FeedTick(float t)
        {
            var f = feeding;
            var a = Current;
            float elapsed = Mathf.Max(0, t - f.start), u = elapsed - f.duration;
            Approach(f, a, elapsed);
            if (u >= 6.4f) { EndFeed(); return; }
            float early = a.Wet ? .32f : a.id == Animal.Rex ? .38f : .74f;
            float down = (early * Smooth(elapsed, .28f, f.duration + .45f) + (1 - early) * Smooth(u, .16f, 3.22f)) * (1 - Smooth(u, 3.84f, 5.95f));
            float show = Smooth(elapsed, .05f, .84f), reach = show * (1 - Smooth(u, 3.14f, 3.98f)), bite = Smooth(u, 3.2f, 3.61f);
            float chew = u > 3.7f && u < 5.5f ? Mathf.Pow(Mathf.Sin((u - 3.7f) * Mathf.PI / 1.8f), 2) * (.5f + .5f * Mathf.Cos((u - 3.7f) * 12)) : 0;
            if (a.Wet)
            {
                a.position.y = a.origin.y + (f.whaleY - a.origin.y) * down;
                a.roll = f.tilt * down;
            }
            else
            {
                a.bodyScaleY = 1;
                a.bend = f.drop * down;
                a.headY = 0;
                a.headZ = -.12f + (f.tilt + .12f) * down;
                a.jawZ = -.018f - .094f * Smooth(u, 1.72f, 3.03f) * (1 - bite) - .102f * chew;
            }
            f.amount = down;
            Watch(f, a, u, down);

            // The arm starts in the first-person view and settles at the animal's mouth.
            float blend = Smooth(u, .45f, 2.93f), armYaw = yaw + AngleDelta(yaw, f.angle) * blend;
            var palm = Vector3.Lerp(f.home + YXZ(pitch, yaw, 0) * new Vector3(.061f, -.208f, -.65f), f.palm, blend);
            var aim = Ry(armYaw) * Rx(pitch * (1 - blend)) * YXZ(Mathf.PI, Mathf.PI / 2 + .49f, -.24f);
            SetRot(offer, aim);
            var arm = palm - aim * new Vector3(.096f, -.048f, 0);
            arm.y -= .45f * (1 - reach);
            SetPos(offer, arm + f.axis * (.115f * (1 - reach)));

            var food = palm + f.axis * (.17f * (1 - show));
            food.y -= .45f * (1 - show);
            if (a.Wet) food = Vector3.Lerp(food, f.point - f.axis * (.43f * Smooth(u, 3.02f, 3.53f)), Smooth(u, 2.13f, 3.26f));
            else food -= f.axis * (.18f * Smooth(u, 3.08f, 3.57f));
            SetPos(meal, food);
            SetRot(meal, YXZ(pitch * (1 - blend), armYaw, 0) * Ry(Mathf.PI / 2 + .49f));
            meal.localScale = Vector3.one * Mathf.Max(.001f, 1 - bite);
            f.mealShown = u < 3.61f;
            if (u > 4.07f && offer.gameObject.activeSelf) { offer.gameObject.SetActive(false); hands[1].gameObject.SetActive(true); }

            FeedMessage = u < 0 ? (a.Wet ? "고래가 헤엄쳐 와요" : "공룡이 다가와요") : u < 3.24f ? OfferText[Index] : u < 3.92f ? "냠!" : "잘 먹었어요!";
        }
    }
}
