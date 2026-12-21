using UnityEngine;

namespace Pudding.Slimes
{
    // Story-specific satellite. The standard Comet supplies movement, impact and interception.
    public sealed class PrincessSatelliteCometConfig : IEntityConfig
    {
        public const string ID="PuddingPrincessSatelliteComet";

        public GameObject CreatePrefab()
        {
            var go=PrincessMeteorConfig.Make(ID,SlimeText.Pick("失效卫星流星","Incoming Derelict Satellite"));
            var comet=go.GetComponent<Comet>();
            comet.impactSound="Meteor_Large_Impact";
            comet.addTiles=0;
            // Comet spawns craterPrefabs before OnImpact. Only PrincessFlight.Place
            // may place this wreck, after checking all 36 cells and the saved phase.
            comet.craterPrefabs=new string[0];
            go.transform.localScale=new Vector3(1.5f,1.5f,1f);
            return go;
        }

        public void OnPrefabInit(GameObject go){}
        public void OnSpawn(GameObject go){}
    }

    public sealed class PrincessSatelliteConfig : IEntityConfig
    {
        internal const int Size=6;
        internal const string ID="PuddingPrincessSatelliteLarge";
        public GameObject CreatePrefab() => PrincessWreckConfig.Make(ID,"satellite3_kanim",Size);
        public void OnPrefabInit(GameObject go) => PrincessWreckConfig.Configure(go);
        public void OnSpawn(GameObject go){}
    }
}
