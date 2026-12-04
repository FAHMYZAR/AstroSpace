using System;
using UnityEngine;

namespace AstroSpace
{
    [Serializable]
    public sealed class CelestialBody
    {
        public string Id;
        public string Name;
        public string Category;
        public string Description;
        public string Group;
        public Color Color;
        public string[] Metrics;
        public Transform Target;
        public float Radius;
        public float ApproachDistance;
    }
}
