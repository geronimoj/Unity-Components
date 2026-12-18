using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace VFlame.AssetManagement
{
    /// <summary>
    /// AssetReference that is slightly faster to work with, with already loaded assets.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class AssetReferenceFast<T> : AssetReferenceT<T> where T : Object
    {
        /// <summary>
        /// Collection of all actively AssetReferenceFasts that have a loaded asset.
        /// </summary>
        static readonly Dictionary<string, object> assetReferences = new Dictionary<string, object>(100);

        /// <summary>
        /// The asset reference we are diverting calls too
        /// </summary>
        AssetReferenceFast<T> trueReference = null;
        /// <summary>
        /// The AssetReference.OperationHandle but type casted.
        /// </summary>
        AsyncOperationHandle<T> typedHandle;
        /// <summary>
        /// The number of times this asset has been loaded.
        /// </summary>
        int refCount = 0;

        public AssetReferenceFast(string guid) : base(guid)
        {
        }

        [System.Obsolete("Use LoadAssetAsync() typeless instead.")]
        public override AsyncOperationHandle<TObject> LoadAssetAsync<TObject>()
        {
            // This function doesn't work with the system due to Type casting crap with operation handles :/ You cannot access the internal operation handle to create a new operation handle.
            throw new System.InvalidOperationException("Use LoadAssetAsync() typeless instead.");
        }

        public void LoadAssetAsync(System.Action<AsyncOperationHandle<T>> onLoaded)
        {
            var operation = LoadAssetAsync();

            // If the operation is invalid, adding to Completed callback just causes an error. Forward the dead handle.
            if (!operation.IsValid())
            {
                onLoaded.SafeInvoke(operation);
                return;
            }

            // If it's already done. Fire the callback immediately
            if (operation.IsDone)
            {
                onLoaded.SafeInvoke(operation);
                return;
            }

            operation.Completed += onLoaded;
        }

        public void LoadAssetAsync(System.Action<T> onLoaded)
        {
            var operation = LoadAssetAsync();

            // If the handle is invalid, report to the developers it's a dead handle and return a null object.
            if (!operation.IsValid())
            {
                Debug.LogError("[ASSET_MANAGEMENT] Load called on invalid handle!");
                onLoaded.SafeInvoke(null);
                return;
            }

            // If it's already done. Fire the callback immediately
            if (operation.IsDone)
            {
                OnOperationComplete(operation);
                return;
            }

            operation.Completed += OnOperationComplete;

            void OnOperationComplete(AsyncOperationHandle<T> op)
            {
                var asset = op.Result;
                onLoaded.SafeInvoke(asset);
            }
        }

        public override AsyncOperationHandle<T> LoadAssetAsync()
        {
            var key = RuntimeKey.ToString();
            var valid = RuntimeKeyIsValid();

            if (!valid)
            {   // Return an invalid handle.
                Debug.LogError("[ASSET_MANAGEMENT] Load called on invalid reference!");
                return default(AsyncOperationHandle<T>);
            }

            refCount++;

            // If we are not referring to ourself, either get or forward the operation to the true reference.
            if (trueReference != this)
            {
                // If we have a trueReference, forward the operation there.
                if (trueReference != null)
                    return trueReference.LoadAssetAsync();

                if (assetReferences.TryGetValue(key, out var handle))
                {
                    // To avoid a compiler error, since I'm overriding this function and cannot hard define T as a asset type. Just gotta assume TObject & T are identical.
                    if (handle is AssetReferenceFast<T> reference)
                    {
                        // Set the true reference, and return a new loading operation from that one.
                        trueReference = reference;
                        return reference.LoadAssetAsync();
                    }
                    else
                    {
                        // Other handle is the wrong type. This shouldn't be possible. Mostly an edge case. return an invalid handle.
                        Debug.LogError($"[ASSET_MANAGEMENT] 2 handles share the same key! This: {key} Other: {((AssetReference)handle).RuntimeKey}");
                        return default(AsyncOperationHandle<T>);
                    }
                }
                else
                {   // Nobody else in the dictionary for this key, set ourself as the target.
                    assetReferences[key] = this;
                    trueReference = this;
                }
            }

            // If the operation has already started, return the existing handle
            if (typedHandle.IsValid())
                return typedHandle;

            // Start up the loading operation.
            typedHandle = base.LoadAssetAsync();
            return typedHandle;
        }

        public override void ReleaseAsset()
        {
            refCount--;

            if (refCount < 0)
            {
                Debug.LogError($"[ASSET_MANAGEMENT] Incorrect Ref Counting: Count {refCount}");
            }

            // If we are pointing to another object handling the reference, forward the release there.
            if (trueReference != this)
            {
                trueReference?.ReleaseAsset();
                if (refCount == 0) trueReference = null;
            }
            else
            {
                // When we hit 0, release the asset.
                if (refCount == 0)
                {
                    // Clear the references and release the loaded asset.
                    assetReferences.Remove(RuntimeKey.ToString());
                    typedHandle = default; // <- I don't think we need to call release on this, as it's just a held copy of the internal operation handle, but type casted.
                    base.ReleaseAsset();
                }
            }
        }
    }
}