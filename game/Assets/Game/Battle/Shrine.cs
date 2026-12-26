// The shrine on its hill. Its stone has one line, r.stone, the way out of a hopeless life (DESIGN.md 8.3).
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Shrine
    {
        const float AskSeconds = 5;
        readonly Field field; readonly V2 at; readonly Item item = new Item(); readonly Label line, second;
        float ask;

        public bool Asked { get; private set; }
        internal Item Item => item;

        public Shrine(Field field, V2 at)
        {
            this.field = field; this.at = at;
            item.Pinched = _ => { if (ask > 0) Asked = true; else ask = AskSeconds; };
            field.Items.Add(item);
            line = new Label(field.Root, 1, Paint.Cold); second = new Label(field.Root, 1, Paint.White);
            line.Show(false); second.Show(false);
        }

        public void Clear() { ask = 0; Asked = false; line.Show(false); second.Show(false); }

        public void Tick(float dt)
        {
            float scale = field.Scale;
            Vector3 stone = field.S.World.ToWorld(at) + Vector3.up * 2;
            item.Active = field.S.Rig.Level != ViewLevel.Human && field.Sim.Result == MatchResult.Running;
            item.At = stone; item.Radius = Mathf.Max(2.5f, 0.04f * scale);
            ask -= dt;
            bool show = item.Active && (item.Hovered || ask > 0);
            line.Show(show); second.Show(show && ask > 0);
            if (!show) return;
            float letter = 0.018f * Mathf.Max(scale, Vector3.Distance(stone, field.Eyes) / 1.6f);
            line.Set(StoryText.Get("r.stone")); line.SetHeight(letter);
            line.T.position = stone + Vector3.up * (3.5f + letter * 2.4f); line.Face(field.Eyes);
            second.Set("Take it again to return"); second.SetHeight(letter * 0.7f);
            second.T.position = line.T.position - Vector3.up * letter * 1.8f; second.Face(field.Eyes);
            field.Marks.OnGround(at, 3.4f, Paint.Cold.With(0.8f), Mark.Ring, ask > 0 ? ask / AskSeconds : 1, 0.88f, 0.6f, 0.25f);
        }
    }
}
