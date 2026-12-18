using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VFlame.AssetManagement
{
    /// <summary>
    /// A collection of assets.
    /// </summary>
    /// <remarks>
    /// This object exists to hold hard references to asset dependencies for the addressable framework. By loading this object, it ensures that all
    /// referenced assets are pre-loaded before required usage.
    /// </remarks>
    public class AssetBundle : Object
    {
        /// <summary>
        /// The list of assets.
        /// </summary>
        [SerializeField] List<Object> assets;

#if UNITY_EDITOR
        /// <summary>
        /// Editor only accessor for asset list
        /// </summary>
        public List<Object> Assets_EDITORONLY
        {
            get
            {
                assets ??= new List<Object>(10);
                return assets;
            }
            set
            {
                // If set to null, re-allocate the list with capacity 0. As this is a unity asset, this should always be defined.
                assets = value;
                assets ??= new List<Object>(0);
            }
        }
#endif
    }
}