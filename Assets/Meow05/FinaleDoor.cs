using UnityEngine;
using UnityEngine.SceneManagement;

namespace Meow05
{
    // Bind the encounter to the existing L05 end station without editing the scene.
    [DefaultExecutionOrder(100)]
    public sealed class FinaleDoor : MonoBehaviour
    {
        Route route;
        Station end;
        Rigidbody2D body;
        PlayerTestHealth health;
        PlayerExtraActions actions;
        StarFinale fight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Bind;
            SceneManager.sceneLoaded += Bind;
        }

        static void Bind(Scene scene, LoadSceneMode mode)
        {
            if(scene.path!="Assets/Scenes/Level05_Graybox.unity")return;
            foreach(var root in scene.GetRootGameObjects()){
                var level=root.GetComponentInChildren<Route>();
                if(!level||level.GetComponent<FinaleDoor>())continue;
                var station=System.Array.Find(level.stations,s=>s.kind==Kind.End);
                if(station==null)continue;
                var door=level.gameObject.AddComponent<FinaleDoor>();
                door.route=level;
                door.end=station;
                door.body=level.actor.GetComponent<Rigidbody2D>();
                door.health=level.actor.GetComponent<PlayerTestHealth>();
                door.actions=level.actor.GetComponent<PlayerExtraActions>();
            }
        }

        void Update()
        {
            if(fight){
                if(Input.GetKeyDown(KeyCode.Backspace))RestartLevel();
                return;
            }
            if(Input.GetKeyDown(KeyCode.E))TryEnterBoss();
        }

        void TryEnterBoss()
        {
            if(fight||!route.isActiveAndEnabled||health.ControlsBlocked||actions.BlocksController||
               !route.actor.IsGrounded||route.actor.IsAttacking||
               Vector2.Distance(body.position,end.Landing)>=1.18f)return;
            foreach(var enemy in route.targets)if(enemy&&!enemy.IsDead)return;
            var host=new GameObject("B05 · 外星小猫的四门信号");
            SceneManager.MoveGameObjectToScene(host,gameObject.scene);
            fight=host.AddComponent<StarFinale>();
            route.enabled=false;
            // ResetCombatTest only visits active targets. Keep the cleared rooms
            // asleep during retries and re-enable them on a full level restart.
            foreach(var enemy in route.targets)if(enemy)enemy.gameObject.SetActive(false);
            fight.Begin(route);
        }

        void RestartLevel()
        {
            if(!fight)return;
            fight.Leave();
            fight=null;
            foreach(var enemy in route.targets)if(enemy)enemy.gameObject.SetActive(true);
            route.enabled=true;
            route.SendMessage("Restart");
        }
    }
}
