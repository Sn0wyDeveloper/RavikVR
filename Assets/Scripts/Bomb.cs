using UnityEngine;
using Photon.Pun;

[RequireComponent(typeof(PhotonView))]
public class NetworkBomb : MonoBehaviourPun
{
    [Header("Explosion Settings")]
    public float explosionRadius = 5f;
    public float explosionForce = 1000f;
    public float upwardsModifier = 2f;

    [Header("Collision Settings")]
    public float impactThreshold = 5f;

    [Header("Effects")]
    public GameObject explosionEffect;
    public AudioClip explodeSound;
    [Range(0f, 1f)]
    public float soundVolume = 1f;

    private Rigidbody rb;
    private bool hasExploded;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!photonView.IsMine || hasExploded)
            return;

        if (collision.relativeVelocity.magnitude >= impactThreshold)
        {
            Explode();
        }
    }

    public void Explode()
    {
        if (!photonView.IsMine || hasExploded)
            return;

        hasExploded = true;

        photonView.RPC(
            nameof(PlayExplosion),
            RpcTarget.All,
            transform.position
        );

        Collider[] objects = Physics.OverlapSphere(
            transform.position,
            explosionRadius
        );

        foreach (Collider col in objects)
        {
            NetworkBomb otherBomb = col.GetComponentInParent<NetworkBomb>();

            if (otherBomb != null && otherBomb != this)
            {
                if (otherBomb.photonView.IsMine)
                {
                    otherBomb.Explode();
                }
            }

            Rigidbody objectRb = col.attachedRigidbody;

            if (objectRb != null && objectRb != rb)
            {
                PhotonView objectView =
                    objectRb.GetComponent<PhotonView>();

                // Only the object's owner applies the force
                if (objectView == null || objectView.IsMine)
                {
                    objectRb.AddExplosionForce(
                        explosionForce,
                        transform.position,
                        explosionRadius,
                        upwardsModifier,
                        ForceMode.Impulse
                    );
                }
            }
        }

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.Destroy(gameObject);
        }
        else
        {
            photonView.RPC(
                nameof(RequestDestroy),
                RpcTarget.MasterClient
            );
        }
    }

    [PunRPC]
    void PlayExplosion(Vector3 position)
    {
        if (explosionEffect != null)
        {
            Instantiate(
                explosionEffect,
                position,
                Quaternion.identity
            );
        }

        if (explodeSound != null)
        {
            AudioSource.PlayClipAtPoint(
                explodeSound,
                position,
                soundVolume
            );
        }
    }

    [PunRPC]
    void RequestDestroy()
    {
        if (PhotonNetwork.IsMasterClient && photonView.IsMine)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}