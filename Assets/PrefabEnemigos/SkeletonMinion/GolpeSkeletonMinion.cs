using UnityEngine;

public sealed class GolpeSkeletonMinion : StateMachineBehaviour
{
    [SerializeField, Range(0f, 1f)] private float inicioGolpe = 0.34f;
    [SerializeField, Range(0f, 1f)] private float finGolpe = 0.64f;

    private EsqueletoEnemigo esqueleto;
    private bool golpeActivo;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo estado, int capa)
    {
        esqueleto = animator.GetComponentInParent<EsqueletoEnemigo>();
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo estado, int capa)
    {
        if (esqueleto == null)
            return;

        bool dentroDelGolpe = !esqueleto.EstaMuerto
            && estado.normalizedTime >= inicioGolpe
            && estado.normalizedTime < finGolpe;
        if (golpeActivo == dentroDelGolpe)
            return;

        golpeActivo = dentroDelGolpe;
        if (golpeActivo)
            esqueleto.ActivarGolpeArma();
        else
            esqueleto.DesactivarGolpeArma();
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo estado, int capa)
    {
        if (golpeActivo && esqueleto != null)
            esqueleto.DesactivarGolpeArma();
        golpeActivo = false;
    }
}
