using System;
using UnityEngine;

public class Enemy : MonoBehaviour
{

    [SerializeField] float Health;
    [SerializeField] float RecoilLength;
    [SerializeField] float RecoilFactor;
    [SerializeField] bool isRecoilling = false; 

    float RecoilTimer;
    Rigidbody2D rb;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Update is called once per frame
    void Update()
    {
        if(Health <= 0)
        {
            Destroy(gameObject);
        }

        if (isRecoilling)
        {
            if (RecoilTimer < RecoilLength)
            {
                RecoilTimer += Time.deltaTime;
            }
            else
            {
                isRecoilling = false;
                RecoilTimer = 0;
            }
        }

    }
    public void EnemyHit (float damagedone, Vector2 _hitDirection, float _hitForce)
    {
        Health -= damagedone;
        if (!isRecoilling)
        { 
            rb.AddForce(_hitForce * RecoilFactor * _hitDirection, ForceMode2D.Impulse);
            isRecoilling = true;
        }
    }

    internal void EnemyHit(float damage)
    {
        throw new NotImplementedException();
    }
}
