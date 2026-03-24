using UnityEngine;

public class AttackAnimationBehaviour : StateMachineBehaviour
{
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        PlayerController.Instance.GetComponent<PlayerStateList>().attacking = false;
    }
}
