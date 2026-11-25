using UnityEngine;

namespace MythicalWars.Game
{
    // The air over the table: dust in the light of the day, fireflies at night.
    internal sealed class Ambience : MonoBehaviour
    {
        private SparkLayer _motes;
        private float _next;

        public bool Night { get; set; }

        public static Ambience Create(Transform parent)
        {
            var ambience = Ui.Rect("Ambience", parent, 0, 0, Ui.Width, Ui.Height).gameObject.AddComponent<Ambience>();
            ambience._motes = SparkLayer.Create(ambience.transform);
            return ambience;
        }

        private void Update()
        {
            _next -= Time.deltaTime;
            if (_next > 0)
                return;
            var at = new Vector2(Random.Range(240, 1680), -Random.Range(180, 900));
            if (Night)
            {
                _next = .22f;
                _motes.Add(at, Random.insideUnitCircle * 26, Random.Range(9f, 16f), Random.Range(4f, 7f),
                    new Color(Random.Range(.45f, .7f), 1, Random.Range(.5f, .8f), .5f), blink: Random.Range(2f, 5f));
            }
            else
            {
                _next = .14f;
                _motes.Add(at, new Vector2(Random.Range(-16, 16), Random.Range(4, 22)), Random.Range(4f, 9f), Random.Range(5f, 9f),
                    new Color(1, .9f, .68f, Random.Range(.06f, .16f)));
            }
        }
    }
}
