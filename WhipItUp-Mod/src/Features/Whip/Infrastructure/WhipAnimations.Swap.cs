// WhipAnimations.Swap.cs - swapping the animator controller

using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using WhipItUp.Core;

namespace WhipItUp.Weapons;

internal static partial class WhipAnimations
{
    /// Sets another controller WITHOUT restarting the animator in its default state: the state of every layer (with its
    /// time) and every float / int / bool parameter are carried over. Expected outcome: true when the controller was
    /// set.
    private static bool Swap(Animator a, RuntimeAnimatorController controller, string who)
    {
        bool swapResult = false;
        if (a != null && controller != null)
        {
            int layers = a.isInitialized ? a.layerCount : 0;
            int[] hashes = new int[layers];
            float[] times = new float[layers];
            for (int l = 0; l < layers; l++)
            {
                AnimatorStateInfo st = a.IsInTransition(l)
                    ? a.GetNextAnimatorStateInfo(l)
                    : a.GetCurrentAnimatorStateInfo(l);
                hashes[l] = st.fullPathHash;
                times[l] = st.normalizedTime;
            }

            CollectParameters(a);
            float speed = a.speed;
            a.runtimeAnimatorController = controller;
            PutParametersBack(a);
            int restored = PlayLayersAgain(a, layers, hashes, times);
            a.speed = speed;
            a.Update(0f);
            Swaps++;
            if (restored < layers)
            {
                SwapsLosingState++;
                LastSwapLoss = who + " -> '" + controller.name + "': " + restored + " of " + layers + " layer state(s)";
            }

            ModLog.Verbose("WhipAnimations: " + who + " controller -> '" + controller.name + "', " + restored + " of " +
                           layers + " layer state(s) and "
                           + (FloatParams.Count + IntParams.Count + BoolParams.Count) +
                           " parameter(s) carried over (layer 0 state " + (layers > 0 ? hashes[0].ToString() : "-") +
                           ")");
            swapResult = a.runtimeAnimatorController == controller;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.Swap", LogPace.Often,
                $"WhipAnimations.Swap: returns {swapResult} - inputs (a={a}, controller={controller}, who={who})");
        }

        return swapResult;
    }

    /// Remembers every float / int / bool parameter of the animator.
    private static void CollectParameters(Animator a)
    {
        FloatParams.Clear();
        IntParams.Clear();
        BoolParams.Clear();
        foreach (AnimatorControllerParameter p in a.isInitialized ? a.parameters : new AnimatorControllerParameter[0])
        {
            if (p.type == AnimatorControllerParameterType.Float)
            {
                FloatParams[p.nameHash] = a.GetFloat(p.nameHash);
            }
            else if (p.type == AnimatorControllerParameterType.Int)
            {
                IntParams[p.nameHash] = a.GetInteger(p.nameHash);
            }
            else if (p.type == AnimatorControllerParameterType.Bool)
            {
                BoolParams[p.nameHash] = a.GetBool(p.nameHash);
            }
            else
            {
                // triggers are one-shot: nothing to carry over
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.CollectParameters", LogPace.Often,
                $"WhipAnimations.CollectParameters: {FloatParams.Count} float, {IntParams.Count} int, " +
                $"{BoolParams.Count} bool");
        }
    }

    /// Sets the remembered parameters on the animator again (after the controller changed).
    private static void PutParametersBack(Animator a)
    {
        foreach (KeyValuePair<int, float> kv in FloatParams)
        {
            a.SetFloat(kv.Key, kv.Value);
        }

        foreach (KeyValuePair<int, int> kv in IntParams)
        {
            a.SetInteger(kv.Key, kv.Value);
        }

        foreach (KeyValuePair<int, bool> kv in BoolParams)
        {
            a.SetBool(kv.Key, kv.Value);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.PutParametersBack", LogPace.Often,
                $"WhipAnimations.PutParametersBack: {FloatParams.Count + IntParams.Count + BoolParams.Count} " +
                $"parameter(s)");
        }
    }

    /// Plays every layer in the state it was in before the swap. Expected outcome: how many layers were restored.
    private static int PlayLayersAgain(Animator a, int layers, int[] hashes, float[] times)
    {
        int restored = 0;
        for (int l = 0; l < layers && l < a.layerCount; l++)
        {
            if (a.HasState(l, hashes[l]))
            {
                a.Play(hashes[l], l, times[l] - (float)Math.Floor(times[l]));
                restored++;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("WhipAnimations.PlayLayersAgain", LogPace.Often,
                $"WhipAnimations.PlayLayersAgain: returns {restored} of {layers} layer(s)");
        }

        return restored;
    }
}
