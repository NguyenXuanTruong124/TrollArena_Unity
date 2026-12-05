using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TrollArena.Client.Player;
using TrollArena.Shared.Player;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

// Runs the real prediction/simulation code without a transport or test account.
public static class MovementPredictionRegression
{
    private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void Run()
    {
        GameObject player = null;
        var checks = new List<string>();
        int exitCode = 0;
        string error = null;
        try
        {
            var rpc = typeof(NetworkPlayerMovement).GetMethod("SubmitMovementInputRpc");
            var attribute = (RpcAttribute)Attribute.GetCustomAttribute(rpc, typeof(RpcAttribute));
            Require(attribute != null, "Movement RPC declaration must exist.");

            player = new GameObject("MovementPredictionRegression");
            player.transform.position = new Vector3(10000f, 100f, 10000f);
            var controller = player.AddComponent<CharacterController>();
            controller.minMoveDistance = 0f;
            var simulation = player.AddComponent<PlayerMovementSimulation>();
            var network = player.AddComponent<NetworkPlayerMovement>();
            var prediction = player.AddComponent<ClientPlayerMovementPrediction>();
            Invoke(simulation, "Awake");
            Invoke(network, "Awake");
            Invoke(prediction, "Awake");
            Field(prediction, "simulation").SetValue(prediction, simulation);

            var positions = new Vector3[5];
            var velocities = new float[5];
            for (uint sequence = 1; sequence <= 4; sequence++)
            {
                prediction.ReceiveInputCommand(new MovementInputCommand(sequence, Vector2.right,
                    MovementConstants.TickDeltaTime, false, false));
                positions[sequence] = player.transform.position;
                velocities[sequence] = simulation.VerticalVelocity;
            }
            Require(Vector3.Distance(positions[1], positions[4]) > 0.1f, "Real simulation must move the player.");
            checks.Add("real CharacterController prediction advances");

            var offset = new Vector3(-1f, 0f, 0f);
            Invoke(prediction, "HandlePendingInputs", new ServerMovementState(
                positions[1] + offset, player.transform.rotation, 1, velocities[1]));
            var history = (List<PredictedMovementState>)Field(prediction, "predictedStates").GetValue(prediction);
            var pending = (List<MovementInputCommand>)Field(prediction, "inputPendings").GetValue(prediction);
            Require(history.Count == 3 && pending.Count == 3, "Acknowledged input must be pruned.");
            checks.Add("acknowledged inputs pruned");
            for (int i = 0; i < history.Count; i++)
            {
                Require(history[i].sequence == i + 2, "Replayed history must preserve sequence order.");
                Require(Vector3.Distance(history[i].position, positions[i + 2] + offset) < 0.005f,
                    "Pending history must contain corrected positions, not the pre-correction path.");
            }
            checks.Add("all pending snapshots rebuilt after correction");

            Vector3 correctedPosition = player.transform.position;
            for (uint ack = 2; ack <= 4; ack++)
            {
                Invoke(prediction, "HandlePendingInputs", new ServerMovementState(
                    positions[ack] + offset, player.transform.rotation, ack, velocities[ack]));
                Require(Vector3.Distance(player.transform.position, correctedPosition) < 0.005f,
                    "Later acknowledgements of an already-corrected path must not pull the player again.");
            }
            checks.Add("successive acknowledgements do not repeat correction");
            Require(history.Count == 0 && pending.Count == 0, "Final acknowledgement must release history.");
            checks.Add("final acknowledgement releases history");
            Invoke(prediction, "HandlePendingInputs", new ServerMovementState(
                positions[2] + offset, Quaternion.identity, 2, velocities[2]));
            Require(Vector3.Distance(player.transform.position, correctedPosition) < 0.005f,
                "Stale acknowledgement must not rewind the player.");
            checks.Add("stale acknowledgement does not rewind");
            Require(attribute.Delivery == RpcDelivery.Reliable,
                "Movement ticks must arrive reliably and in order.");
            checks.Add("ordered movement tick delivery");
            foreach (string name in new[] { "RT_CharacterPreview", "RT_InventoryPreview" })
            {
                var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(
                    "Assets/_TrollArena/Data/RenderTextures/" + name + ".renderTexture");
                Require(texture != null && texture.depthStencilFormat !=
                    UnityEngine.Experimental.Rendering.GraphicsFormat.None,
                    name + " camera output must have a depth buffer for URP Render Graph.");
                checks.Add(name + " has a depth buffer");
            }
        }
        catch (Exception exception)
        {
            exitCode = 1;
            error = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            if (player != null) UnityEngine.Object.DestroyImmediate(player);
            var output = Environment.GetEnvironmentVariable("TROLL_MOVEMENT_TEST_RESULT");
            if (!string.IsNullOrEmpty(output))
                File.WriteAllText(output, JsonUtility.ToJson(new Result
                { passed = exitCode == 0, checks = checks.ToArray(), error = error }, true));
            Debug.Log("MOVEMENT_REGRESSION: " + (exitCode == 0 ? "PASS" : "FAIL"));
            EditorApplication.Exit(exitCode);
        }
    }

    private static FieldInfo Field(object target, string name) => target.GetType().GetField(name, PrivateInstance);
    private static void Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, PrivateInstance).Invoke(target, args);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    [Serializable] private class Result { public bool passed; public string[] checks; public string error; }
}
