using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GorillaComputerKey : MonoBehaviour
{
    public string character;
    public bool test;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<GorillaFinger>())
        {
            	this.GetComponent<Renderer>().material = GorillaTerminal.instance.buttonConfig.pressed;
            	GorillaTerminal.instance.PressedButton(this);
	GorillaVibrationManager.instance.VibrateBro(other.GetComponent<GorillaFinger>().left, 0.15f, 0.055f);
            	GorillaTerminal.instance.buttonConfig.keySound.Play();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.GetComponent<GorillaFinger>())
            this.GetComponent<Renderer>().material = GorillaTerminal.instance.buttonConfig.unpressed;
    }

    private void Update()
    {
        if (test)
        {
	test = false;
            	this.GetComponent<Renderer>().material = GorillaTerminal.instance.buttonConfig.pressed;
            	GorillaTerminal.instance.PressedButton(this);
            	GorillaTerminal.instance.buttonConfig.keySound.Play();
	this.GetComponent<Renderer>().material = GorillaTerminal.instance.buttonConfig.unpressed;
        }
    }
}