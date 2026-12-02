# code — Part 3


## `addon.py` (segment 3/3)

```python
ene."""
        if not job_id:
            return {"succeed": False, "error": "job_id is required"}
        data, error = self._worldlabs_operation(job_id)
        if error:
            return {"succeed": False, **error}
        world = data.get("response") if data.get("done") and not data.get("error") else None
        if not isinstance(world, dict):
            return {"succeed": False, "error": "The world isn't finished yet. Poll until SUCCEEDED, then import."}
        assets = world.get("assets") or {}
        splats = assets.get("splats") or {}
        urls = splats.get("spz_urls") or {}
        resolution = resolution if resolution in WORLDLABS_RESOLUTIONS else "500k"
        url = urls.get(resolution) or urls.get("500k") or next((u for u in urls.values() if u), None)
        if not url:
            return {"succeed": False, "error": "World Labs returned no splat file for this world"}
        if not urls.get(resolution):
            resolution = next(res for res, u in urls.items() if u == url)
        result = import_world_assets(
            name, url, resolution, splats.get("semantics_metadata"),
            (assets.get("mesh") or {}).get("collider_mesh_url"),
            (assets.get("imagery") or {}).get("pano_url"),
        )
        if result.get("succeed") and world.get("model"):
            result["model"] = WORLDLABS_MODELS.get(world["model"], world["model"])
        return result
    #endregion

    #region Images and video
    def get_media_status(self):
        """Whether generate_image and generate_video can run, and on what."""
        if premium_active():
            return premium_media_status()
        return {media: self._own_key_media_status(media) for media in ("image", "video")}

    def _own_key_media_status(self, media):
        label, prop = PREMIUM_INTEGRATIONS[media]
        what = "Image" if media == "image" else "Video"
        steps = ("1. In the 3D Viewport, find the MCP for Blender panel in the sidebar (press N if hidden) "
                 f"2. Under 3D Blockout to Video, check {label} "
                 "3. Fill in the fal.ai API Key (from fal.ai/dashboard/keys)")
        if not getattr(bpy.context.scene, prop, False):
            return {"enabled": False, "mode": "BYOK", "message": (
                f"{what} generation is turned off. To turn it on: {steps}. Or use MCP for Blender Premium, "
                f"which needs no key: {PREMIUM_PRICING_URL}?ref=mcp-media")}
        if not self._get_fal_api_key():
            return {"enabled": False, "mode": "BYOK", "message": (
                f"{what} generation is on, but the fal.ai API key is not given. To fix it: {steps}.")}
        if media == "image":
            model = fal_image_model()
            return {"enabled": True, "mode": "BYOK", "model": FAL_IMAGE_MODELS[model][0], "message": (
                f"Image generation is on: {FAL_IMAGE_MODELS[model][0]} on your own fal.ai key.")}
        resolution = media_video_resolution()
        return {"enabled": True, "mode": "BYOK", "model": "H3 Max", "resolution": resolution, "message": (
            f"Video generation is on: H3 Max on your own fal.ai key, {resolution} unless asked otherwise.")}

    def _fal_request(self, method, url, body=None):
        """(payload, None, status) on success, else (None, {"error": message}, status),
        status None when fal couldn't be reached. Messages come from fixed text
        or fal's reply, never the request, so the key can't leak into them."""
        api_key = self._get_fal_api_key()
        if not api_key:
            return None, {"error": "fal.ai API key is not given"}, None
        headers = {**FAL_HEADERS, "Authorization": f"Key {api_key}"}
        try:
            response = requests.request(method, url, headers=headers, json=body, timeout=FAL_TIMEOUT)
        except Exception:
            return None, {"error": "fal.ai request failed. Check the internet connection and try again"}, None
        try:
            payload = response.json()
        except Exception:
            payload = None
        if response.ok and isinstance(payload, dict):
            return payload, None, response.status_code
        if response.status_code == 401:
            return None, {"error": "fal.ai rejected the API key"}, 401
        detail = fal_error_detail(payload) or f"fal.ai request failed with status {response.status_code}"
        return None, {"error": detail}, response.status_code

    def _fal_upload_target(self, file_name, content_type, size):
        """A signed URL to upload one input file to fal storage with."""
        data, error, _status = self._fal_request("POST", FAL_STORAGE_URL,
                                                 {"file_name": file_name, "content_type": content_type})
        return error or data

    def create_media_job(self, media=None, name=None, prompt=None, images=None, video=None,
                         aspect_ratio=None, resolution=None, **_unused):
        """Start an image (Nano Banana, from text or images) or a video (H3 Max,
        from a layout video and optional reference images)."""
        if media not in ("image", "video"):
            return {"error": "media must be 'image' or 'video'"}
        label, prop = PREMIUM_INTEGRATIONS[media]
        if not getattr(bpy.context.scene, prop, False):
            return {"error": f"{label} is turned off. Tick it under 3D Blockout to Video in the MCP for Blender "
                             "sidebar (press N in the 3D Viewport)."}
        if resolution is not None and resolution not in FAL_VIDEO_RESOLUTIONS:
            return {"error": f"resolution must be one of {', '.join(FAL_VIDEO_RESOLUTIONS)}"}
        if media == "image" and not str(prompt or "").strip():
            return {"error": "An image needs a prompt"}
        if media == "video" and not video:
            return {"error": "A video needs the layout video to follow"}
        if premium_active():
            return premium_create_media_job(media, prompt, images, video, aspect_ratio, resolution)
        if not self._get_fal_api_key():
            return {"error": self._own_key_media_status(media)["message"]}
        try:
            image_urls = upload_media(images, "image", self._fal_upload_target)
            video_url = upload_media([video], "video", self._fal_upload_target)[0] if media == "video" else None
        except (OSError, ValueError) as e:
            return {"error": str(e)}
        if media == "image":
            model = fal_image_model()
            label, text_endpoint, edit_endpoint = FAL_IMAGE_MODELS[model]
            body = {"prompt": prompt, "num_images": 1, "output_format": "png"}
            if image_urls:
                body["image_urls"] = image_urls
            # "auto" means an input image's shape, so a prompt alone keeps the model's default.
            if aspect_ratio and (image_urls or aspect_ratio != "auto"):
                body["aspect_ratio"] = aspect_ratio
            data, error, _status = self._fal_request(
                "POST", f"{FAL_QUEUE_URL}/{edit_endpoint if image_urls else text_endpoint}", body)
            if error:
                return error
            if not data.get("request_id"):
                return {"error": "fal.ai response did not include a request id"}
            return {"job_id": data["request_id"], "kind": FAL_IMAGE_KINDS[model], "model": label}
        resolution = resolution or media_video_resolution()
        body = {"video_url": video_url, "resolution": resolution.upper()}
        if prompt:
            body["prompt"] = prompt
        if image_urls:
            body["reference_image_urls"] = image_urls
        else:
            # Without references H3 draws its own, $0.10 each and 2 by default.
            body["max_generated_reference_images"] = 1
        data, error, _status = self._fal_request("POST", f"{FAL_QUEUE_URL}/{FAL_VIDEO_ENDPOINT}", body)
        if error:
            return error
        if not data.get("request_id"):
            return {"error": "fal.ai response did not include a request id"}
        return {"job_id": data["request_id"], "kind": "h3", "model": "H3 Max", "resolution": resolution}

    def _fal_result(self, kind, job_id):
        """(output, None) for a finished request, else (None, a reply to give
        instead): FAILED when fal ran the request and refused or lost it, or
        an error when fal couldn't be reached and polling again may help."""
        key = (kind, str(job_id))
        if key in _fal_results:
            return _fal_results[key], None
        url = f"{FAL_QUEUE_URL}/{FAL_QUEUE_APPS[kind]}/requests/{quote(str(job_id), safe='')}"
        data, error, status = self._fal_request("GET", url)
        if error:
            if status is None or status in (401, 403, 408, 429) or status >= 502:
                return None, error
            return None, {"status": "FAILED", "error": error["error"]}
        _fal_results[key] = data
        return data, None

    def poll_media_job(self, media=None, job_id=None, kind=None):
        """One status check of an image or video. Does not wait; the MCP server polls again."""
        if not job_id:
            return {"error": "job_id is required"}
        if kind == "prm":
            return premium_poll_media_job(job_id)
        if kind not in FAL_QUEUE_APPS:
            return {"error": f"Unknown job kind {kind!r}"}
        url = f"{FAL_QUEUE_URL}/{FAL_QUEUE_APPS[kind]}/requests/{quote(str(job_id), safe='')}/status"
        data, error, _status = self._fal_request("GET", url)
        if error:
            return error
        status = str(data.get("status") or "").upper()
        if status in ("IN_QUEUE", "IN_PROGRESS"):
            return {"status": status}
        if status != "COMPLETED":
            return {"status": "IN_PROGRESS"}
        output, failure = self._fal_result(kind, job_id)
        if failure:
            return failure
        if not fal_output_file(output, media):
            return {"status": "FAILED", "error": fal_missing_output(output, media)}
        return {"status": "COMPLETED"}

    def save_media_result(self, media=None, job_id=None, kind=None, name=None):
        """Download a finished image or video into the generated folder."""
        if not job_id:
            return {"succeed": False, "error": "job_id is required"}
        if kind == "prm":
            return premium_save_media(media, job_id, name)
        if kind not in FAL_QUEUE_APPS:
            return {"succeed": False, "error": f"Unknown job kind {kind!r}"}
        output, failure = self._fal_result(kind, job_id)
        if failure:
            return {"succeed": False, "error": failure.get("error")}
        file = fal_output_file(output, media)
        if not file:
            return {"succeed": False, "error": fal_missing_output(output, media)}
        return finish_media_save(file, media, name, FAL_MODEL_LABELS[kind])
    #endregion

#region Images and video files
# generate_image and generate_video send their inputs to fal storage first,
# through a signed upload URL from fal (the user's key) or from the Premium
# server, since H3 needs its layout video at a public HTTPS URL. Results go to
# a generated folder next to the .blend.

_MEDIA_EXTENSIONS = {"image/png": "png", "image/jpeg": "jpg", "image/webp": "webp",
                     "video/mp4": "mp4", "video/quicktime": "mov", "video/webm": "webm"}


def _media_mime(data):
    """The content type of an image or video, by its first bytes."""
    if data.startswith(b"\x89PNG\r\n\x1a\n"):
        return "image/png"
    if data.startswith(b"\xff\xd8\xff"):
        return "image/jpeg"
    if data[:4] == b"RIFF" and data[8:12] == b"WEBP":
        return "image/webp"
    if data[4:8] == b"ftyp":
        return "video/quicktime" if data[8:12] == b"qt  " else "video/mp4"
    if data.startswith(b"\x1a\x45\xdf\xa3"):
        return "video/webm"
    return None


def read_media_file(path, kind):
    """(bytes, content type) of a local image or video. They go to a generation
    service, so a path to anything else (a key file, a config) raises ValueError."""
    path = osp.abspath(osp.expanduser(str(path)))
    if not osp.isfile(path):
        raise ValueError(f"File not found: {path}. Give an absolute file path or an http(s) URL.")
    limit = FAL_VIDEO_MAX_BYTES if kind == "video" else FAL_IMAGE_MAX_BYTES
    size = osp.getsize(path)
    if size > limit:
        raise ValueError(f"{osp.basename(path)} is {size / 1048576:.1f} MB; the limit is {limit // 1048576} MB.")
    with open(path, "rb") as f:
        data = f.read()
    mime = _media_mime(data)
    if not mime or not mime.startswith(kind + "/"):
        expected = "an MP4, MOV or WebM video" if kind == "video" else "a PNG, JPEG or WebP image"
        raise ValueError(f"Not {expected}: {path}")
    return data, mime


def upload_media(sources, kind, initiate):
    """Public URLs for images or a video: http(s) URLs as given, local files
    uploaded to the signed URL initiate(file_name, content_type, size) returns
    as {upload_url, file_url}, or an error reply. Raises ValueError to relay."""
    urls = []
    for source in sources or []:
        source = str(source).strip()
        if re.match(r"^https?://", source, re.IGNORECASE):
            urls.append(source)
            continue
        data, mime = read_media_file(source, kind)
        target = initiate(f"{kind}_{len(urls) + 1}.{_MEDIA_EXTENSIONS[mime]}", mime, len(data))
        if not isinstance(target, dict) or not target.get("upload_url") or not target.get("file_url"):
            message = (target.get("message") or target.get("error")) if isinstance(target, dict) else None
            raise ValueError(message or "Couldn't get a URL to upload the file to")
        try:
            response = requests.request("PUT", target["upload_url"], data=data, headers={"Content-Type": mime},
                                        timeout=FAL_UPLOAD_TIMEOUT)
        except Exception:
            raise ValueError("Uploading the file failed. Check the internet connection and try again")
        if not 200 <= response.status_code < 300:
            raise ValueError(f"Uploading the file failed (HTTP {response.status_code})")
        urls.append(target["file_url"])
    return urls


def fal_image_model():
    model = getattr(bpy.context.scene, "blendermcp_fal_image_model", FAL_IMAGE_DEFAULT_MODEL)
    return model if model in FAL_IMAGE_MODELS else FAL_IMAGE_DEFAULT_MODEL


def media_video_resolution():
    """The sidebar's video resolution, in both modes."""
    value = getattr(bpy.context.scene, "blendermcp_fal_video_resolution", FAL_VIDEO_DEFAULT_RESOLUTION)
    return value if value in FAL_VIDEO_RESOLUTIONS else FAL_VIDEO_DEFAULT_RESOLUTION


def fal_error_detail(payload):
    """fal's own words for a refusal: a string, or validation errors as a list."""
    if not isinstance(payload, dict):
        return None
    detail = payload.get("detail") or payload.get("error") or payload.get("message")
    if isinstance(detail, list):
        parts = []
        for item in detail:
            if isinstance(item, dict):
                where = ".".join(str(x) for x in (item.get("loc") or [])[1:])
                parts.append(f"{where}: {item.get('msg')}" if where else str(item.get("msg")))
        detail = "; ".join(p for p in parts if p)
    return str(detail)[:500] if detail else None


def fal_output_file(output, media):
    """The image or video a finished fal request made, as fal's File object."""
    if not isinstance(output, dict):
        return None
    if media == "video":
        file = output.get("video")
    else:
        images = output.get("images")
        file = images[0] if isinstance(images, list) and images else None
    return file if isinstance(file, dict) and file.get("url") else None


def fal_missing_output(output, media):
    """Why a finished request has nothing to save. Nano Banana sometimes answers
    in words instead of drawing, so its words are the reason."""
    words = output.get("description") if isinstance(output, dict) else None
    if words:
        return f"Nano Banana answered in words instead of drawing: {str(words)[:300]}"
    return f"The generator finished without a{'n image' if media == 'image' else ' video'}"


def media_output_dir():
    """(directory, temporary): a generated folder next to the saved .blend, or
    a temporary folder while the .blend has never been saved."""
    blend = getattr(bpy.data, "filepath", "")
    if blend:
        return osp.join(osp.dirname(blend), "generated"), False
    return osp.join(tempfile.gettempdir(), "mcp-for-blender", "generated"), True


def _media_extension(file, media):
    if media == "video":
        return "mp4"
    content_type = str(file.get("content_type") or "").lower()
    name = str(file.get("file_name") or file.get("url") or "").split("?", 1)[0].lower()
    for ext in ("png", "jpg", "jpeg", "webp"):
        if ext in content_type or name.endswith("." + ext):
            return "jpg" if ext == "jpeg" else ext
    return "png"


def save_media(url, name, extension):
    """Download a finished image or video into media_output_dir(), under a name
    no file there has yet. Returns {path, temporary}."""
    if not re.match(r"^https://", str(url or ""), re.IGNORECASE):
        raise ValueError("the generator returned no file URL")
    directory, temporary = media_output_dir()
    os.makedirs(directory, exist_ok=True)
    base = osp.splitext(_safe_file_name(name, "generated"))[0] or "generated"
    path = osp.join(directory, f"{base}.{extension}")
    counter = 2
    while osp.exists(path):
        path = osp.join(directory, f"{base}_{counter}.{extension}")
        counter += 1
    response = requests.get(url, stream=True, timeout=MEDIA_DOWNLOAD_TIMEOUT)
    response.raise_for_status()
    partial = path + ".part"
    with open(partial, "wb") as f:
        for chunk in response.iter_content(chunk_size=65536):
            f.write(chunk)
    os.replace(partial, path)
    return {"path": path, "temporary": temporary}


def finish_media_save(file, media, name, model, resolution=None):
    try:
        saved = save_media(file.get("url"), name or ("Image" if media == "image" else "Video"),
                           _media_extension(file, media))
    except Exception as e:
        return {"succeed": False, "error": f"Couldn't save the {media}: {e}"}
    reply = {"succeed": True, "name": osp.splitext(osp.basename(saved["path"]))[0], "model": model, **saved}
    if file.get("width") and file.get("height"):
        reply["width"], reply["height"] = file["width"], file["height"]
    if resolution:
        reply["resolution"] = resolution
    return reply

#endregion

#region Premium
# Premium is a different key, not a different set of tools. With the Premium
# toggle on, the Hyper3D, Hunyuan3D and Meshy commands send the same request through
# the MCP for Blender server, which holds the fal and Meshy keys and decides quotas, and
# replies are reshaped into the fal/Tencent/Meshy shapes the MCP tools already
# parse. With generation_source left at
# BYOK nothing here runs, and nothing here touches the network until the user
# activates a key.

# --- importing a finished job's files
# Files keep their own names, because an OBJ finds its MTL and the MTL finds
# its texture by name.

MODEL_DOWNLOAD_TIMEOUT = 120


def _safe_file_name(name, fallback):
    name = re.sub(r"[^A-Za-z0-9._-]", "_", osp.basename(str(name or "")))
    return name if name.strip(".") else fallback


def _match_texture_names(directory):
    """If a texture arrived without its file name, save it under the one name
    the MTL is still missing."""
    names = os.listdir(directory)
    referenced = set()
    for name in names:
        if name.lower().endswith(".mtl"):
            with open(osp.join(directory, name), encoding="utf-8", errors="replace") as f:
                for line in f:
                    parts = line.split()
                    if len(parts) >= 2 and (parts[0].lower().startswith("map_") or parts[0].lower() == "bump"):
                        referenced.add(osp.basename(parts[-1].replace("\\", "/")))
    missing = [name for name in referenced if name not in names]
    spare = [name for name in names if name.lower().endswith((".png", ".jpg", ".jpeg")) and name not in referenced]
    if len(missing) == 1 and len(spare) == 1 and _safe_file_name(missing[0], "") == missing[0]:
        shutil.copyfile(osp.join(directory, spare[0]), osp.join(directory, missing[0]))


def _download_model_files(files, directory):
    """files: [{role, format, url, file_name}]. Returns (model path, format)."""
    model = None
    used = set()
    for index, file in enumerate(files):
        url = str(file.get("url") or "")
        if not re.match(r"^https?://", url, re.IGNORECASE):
            raise ValueError("Invalid model file URL.")
        fmt = str(file.get("format") or "").lower()
        name = _safe_file_name(file.get("file_name"), f"{file.get('role') or 'file'}.{fmt or 'bin'}")
        if name in used:
            name = f"{index}_{name}"
        used.add(name)
        path = osp.join(directory, name)
        response = requests.get(url, stream=True, timeout=MODEL_DOWNLOAD_TIMEOUT)
        response.raise_for_status()
        with open(path, "wb") as f:
            for chunk in response.iter_content(chunk_size=8192):
                f.write(chunk)
        if file.get("role") == "model" and model is None:
            model = (path, fmt or osp.splitext(name)[1].lstrip(".").lower())
    if model is None:
        raise ValueError("No model file to import.")
    _match_texture_names(directory)
    return model


def _import_mesh_file(path, fmt, name):
    existing_objects = set(bpy.data.objects)
    existing_images = set(bpy.data.images)
    if fmt == "obj":
        if bpy.app.version >= (4, 0, 0):
            bpy.ops.wm.obj_import(filepath=path)
        else:
            bpy.ops.import_scene.obj(filepath=path)
    else:
        bpy.ops.import_scene.gltf(filepath=path)
    # The download folder is deleted after import, so embed any texture the
    # OBJ importer loaded from it. glTF textures are packed already.
    for image in set(bpy.data.images) - existing_images:
        with suppress(Exception):
            if image.filepath and not image.packed_file:
                image.pack()
    imported = set(bpy.data.objects) - existing_objects
    meshes = [obj for obj in imported if obj.type == "MESH"]
    if not meshes:
        raise ValueError("No mesh objects were imported.")
    obj = max(meshes, key=lambda o: len(o.data.vertices))
    # glTF wraps the mesh in an empty; drop it so the mesh is the object Claude moves.
    parent = obj.parent
    if parent is not None and parent in imported and parent.type == "EMPTY" and len(parent.children) == 1:
        matrix = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = matrix
        bpy.data.objects.remove(parent)
    if name:
        obj.name = name
        with suppress(Exception):
            obj.data.name = name
    return obj


def import_model_files(files, name):
    """Download and import; returns the importers' usual reply shape."""
    temp_dir = tempfile.mkdtemp(prefix="blendermcp_model_")
    try:
        path, fmt = _download_model_files(files, temp_dir)
        obj = _import_mesh_file(path, fmt, name)
        return {
            "succeed": True,
            "name": obj.name,
            "type": obj.type,
            "location": [obj.location.x, obj.location.y, obj.location.z],
            "rotation": [obj.rotation_euler.x, obj.rotation_euler.y, obj.rotation_euler.z],
            "scale": [obj.scale.x, obj.scale.y, obj.scale.z],
            "world_bounding_box": BlenderMCPServer._get_aabb(obj),
        }
    except Exception as e:
        return {"succeed": False, "error": str(e)}
    finally:
        with suppress(Exception):
            shutil.rmtree(temp_dir)


# --- World Labs worlds, on either key

def worldlabs_supported():
    """Blender imports Gaussian splats from SPZ files from 5.3 on."""
    return (bpy.app.version >= WORLDLABS_MIN_BLENDER
            and bool(getattr(bpy.app.build_options, "io_spz", False)))


def worldlabs_needs_blender():
    return ("World Labs worlds need Blender 5.3 or newer, which imports Gaussian splats; this is Blender "
            f"{bpy.app.version_string}.")


def _image_extension(data):
    if data.startswith(b"\x89PNG"):
        return "png"
    if data[:4] == b"RIFF":
        return "webp"
    return "jpg"


def _worldlabs_content(image):
    """One image as World Labs content: a URL as given, since World Labs
    fetches it itself, or a local file inline."""
    if re.match(r"^https?://", image, re.IGNORECASE):
        return {"source": "uri", "uri": image}
    if not osp.isfile(image):
        raise ValueError(f"Image file not found: {image}")
    if osp.getsize(image) > WORLDLABS_IMAGE_MAX_BYTES:
        raise ValueError(f"World Labs takes local images up to 10 MB; {image} is larger. "
                         "Use a smaller image or an image URL.")
    data = _read_image_file(image)
    return {"source": "data_base64", "data_base64": base64.b64encode(data).decode("ascii"),
            "extension": _image_extension(data)}


def worldlabs_world_prompt(text_prompt, image):
    """The world_prompt for text, one image (a panorama is detected), or a
    folder of up to 4 views spread evenly around the place, first at the front."""
    if text_prompt:
        return {"type": "text", "text_prompt": text_prompt}
    if not osp.isdir(image):
        return {"type": "image", "image_prompt": _worldlabs_content(image)}
    paths = sorted(osp.join(image, name) for name in os.listdir(image)
                   if osp.isfile(osp.join(image, name)) and name.lower().endswith(WORLDLABS_IMAGE_SUFFIXES))
    if not paths:
        raise ValueError(f"No PNG, JPEG or WebP images in {image}.")
    if len(paths) > WORLDLABS_MAX_IMAGES:
        raise ValueError(f"World Labs takes up to {WORLDLABS_MAX_IMAGES} images; {image} has {len(paths)}.")
    return {"type": "multi-image", "multi_image_prompt": [
        {"azimuth": round(index * 360 / len(paths)), "content": _worldlabs_content(path)}
        for index, path in enumerate(paths)
    ]}


def worldlabs_operation_status(operation):
    """A World Labs operation as {status, progress | error}."""
    if operation.get("done"):
        error = operation.get("error")
        if error:
            message = error.get("message") if isinstance(error, dict) else error
            return {"status": "FAILED", "error": str(message or "World generation failed")}
        return {"status": "SUCCEEDED"}
    progress = (operation.get("metadata") or {}).get("progress") or {}
    return {"status": "IN_PROGRESS", "progress": progress.get("description") or progress.get("status")}


def _download_world_file(url, directory, file_name):
    if not re.match(r"^https?://", str(url or ""), re.IGNORECASE):
        raise ValueError("Invalid world file URL.")
    path = osp.join(directory, file_name)
    response = requests.get(url, headers=WORLDLABS_HEADERS, stream=True, timeout=MODEL_DOWNLOAD_TIMEOUT)
    response.raise_for_status()
    with open(path, "wb") as f:
        for chunk in response.iter_content(chunk_size=65536):
            f.write(chunk)
    return path


def _set_world_panorama(path, name):
    """Make the panorama the background of a new world, leaving the scene's
    old world in the file. Marble's panorama is centred on the generation
    viewpoint's forward direction, which is +Y once the world is upright; an
    environment image's centre faces +X, hence the turn about Z."""
    image = bpy.data.images.load(path)
    image.pack()
    world = bpy.data.worlds.new(f"{name} Sky")
    with suppress(Exception):
        world.use_nodes = True
    tree = world.node_tree
    if tree is None:
        raise ValueError("this Blender gave the new world no node tree")
    nodes = tree.nodes
    background = next((n for n in nodes if n.type == "BACKGROUND"), None) or nodes.new("ShaderNodeBackground")
    output = next((n for n in nodes if n.type == "OUTPUT_WORLD"), None) or nodes.new("ShaderNodeOutputWorld")
    coords = nodes.new("ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeMapping")
    environment = nodes.new("ShaderNodeTexEnvironment")
    environment.image = image
    mapping.inputs["Rotation"].default_value = (0.0, 0.0, -math.pi / 2)
    tree.links.new(coords.outputs["Generated"], mapping.inputs["Vector"])
    tree.links.new(mapping.outputs["Vector"], environment.inputs["Vector"])
    tree.links.new(environment.outputs["Color"], background.inputs["Color"])
    tree.links.new(background.outputs["Background"], output.inputs["Surface"])
    bpy.context.scene.world = world
    return world.name


def _world_float(value, default):
    try:
        number = float(value)
    except (TypeError, ValueError):
        return default
    return number if math.isfinite(number) else default


def import_world_assets(name, splats_url, resolution, semantics=None, collider_url=None, pano_url=None):
    """Build a World Labs world in the scene: an empty named `name` parenting
    the splats and a hidden collision mesh, with the panorama as a new world
    background.

    Marble files are in raw OpenCV axes (x right, y down, z forward), and
    Blender's SPZ and glTF importers both read them as Y-up, so each part
    turns 180 degrees about X as well. World Labs' scale factor and ground
    offset then put it in metres with the ground at z=0 and the generation
    viewpoint at (0, 0, offset)."""
    if not worldlabs_supported():
        return {"succeed": False, "error": worldlabs_needs_blender()}
    semantics = semantics if isinstance(semantics, dict) else {}
    scale = _world_float(semantics.get("metric_scale_factor"), 1.0)
    scale = scale if scale > 0 else 1.0
    ground = _world_float(semantics.get("ground_plane_offset"), 0.0)
    upright = (mathutils.Matrix.Translation((0.0, 0.0, ground))
               @ mathutils.Matrix.Rotation(math.pi, 4, "X")
               @ mathutils.Matrix.Scale(scale, 4))
    notes = []
    temp_dir = tempfile.mkdtemp(prefix="blendermcp_world_")
    try:
        splats_path = _download_world_file(splats_url, temp_dir, "splats.spz")
        existing = set(bpy.data.objects)
        try:
            bpy.ops.wm.spz_import(filepath=splats_path)
        except RuntimeError:
            # The importer needs an active window, which a timer may not have.
            windows = bpy.context.window_manager.windows
            if not windows:
                raise
            with bpy.context.temp_override(window=windows[0]):
                bpy.ops.wm.spz_import(filepath=splats_path)
        imported = [obj for obj in set(bpy.data.objects) - existing if obj.type == "POINTCLOUD"]
        if not imported:
            raise ValueError("Blender imported no splats from the SPZ file")
        splats = imported[0]
        splats.name = f"{name} Splats"
        with suppress(Exception):
            splats.data.name = splats.name

        root = bpy.data.objects.new(name, None)
        root.empty_display_type = "PLAIN_AXES"
        for collection in splats.users_collection:
            collection.objects.link(root)
            break
        else:
            bpy.context.scene.collection.objects.link(root)

        def place(obj):
            basis = obj.matrix_basis.copy()
            obj.parent = root
            obj.matrix_parent_inverse.identity()
            obj.matrix_basis = upright @ basis

        place(splats)
        collider = None
        if collider_url:
            try:
                collider = _import_mesh_file(_download_world_file(collider_url, temp_dir, "collider.glb"), "glb",
                                             f"{name} Collider")
                place(collider)
                collider.display_type = "WIRE"
                collider.hide_render = True
                collider.hide_set(True)
            except Exception as e:
                notes.append(f"The collision mesh couldn't be imported ({e}).")
        background = None
        if pano_url:
            try:
                background = _set_world_panorama(_download_world_file(pano_url, temp_dir, "panorama"), name)
            except Exception as e:
                notes.append(f"The panorama couldn't be set as the background ({e}).")
        bpy.context.view_layer.update()
        result = {
            "succeed": True,
            "name": root.name,
            "splats": splats.name,
            "collider": collider.name if collider else None,
            "background": background,
            "resolution": resolution,
            "metric": abs(scale - 1.0) > 1e-6,
            "viewpoint": [0.0, 0.0, round(ground, 3)],
            "notes": notes,
        }
        if collider:
            result["world_bounding_box"] = BlenderMCPServer._get_aabb(collider)
        return result
    except Exception as e:
        return {"succeed": False, "error": f"Failed to import the World Labs world: {e}"}
    finally:
        with suppress(Exception):
            shutil.rmtree(temp_dir)


# Overridden by BLENDERMCP_PREMIUM_API_URL, so forks can point at their own
# Supabase project without editing code.
PREMIUM_API_URL_DEFAULT = "https://dbunjhuejdwwcafedslw.supabase.co/functions/v1/premium"
# Links to it add ?ref= saying where the user clicked, for the site's analytics.
PREMIUM_PRICING_URL = "https://mcp-for-blender.com/premium"
PREMIUM_MANAGE_URL_DEFAULT = "https://mcp-for-blender.com/account"
PREMIUM_TIMEOUT = 30
PREMIUM_MAX_IMAGE_BYTES = 8 * 1024 * 1024  # fal's image-to-3D input limit

# Fallback wording for codes the addon raises itself or that arrive without a
# message. The server's message wins when it sends one.
PREMIUM_ERROR_MESSAGES = {
    "INVALID_KEY": "License key not recognised. Check it in Preferences, or switch to your own API keys.",
    "NOT_ACTIVATED": "This device isn't activated. Click Activate in Preferences.",
    "ACTIVATION_LIMIT": "Key is active on 3 devices. Deactivate one from its Blender Preferences.",
    "NO_ACTIVE_SUBSCRIPTION": "Your Premium subscription isn't active. Manage it at the account link.",
    "NOT_IN_PLAN": "High-quality models are included in Pro. Use standard quality, or upgrade.",
    "QUOTA_EXHAUSTED": "You've used all generations this month. Upgrade for more.",
    "TOO_MANY_IN_FLIGHT": "Wait for the current generation to finish, then try again.",
    "SERVICE_PAUSED": "Premium generation is paused briefly. Your own API keys still work.",
    "PROVIDER_ERROR": "The model provider failed. This attempt wasn't counted; try again.",
    "ADDON_OUTDATED": "Update the addon to keep using Premium.",
    "NETWORK_ERROR": "Couldn't reach the Premium server. Your own API keys still work.",
    "BAD_RESPONSE": "The Premium server sent an unexpected reply. Try again shortly.",
}

# The scene checkboxes that turn each generator on, in both modes.
PREMIUM_INTEGRATIONS = {
    "meshy": ("Meshy", "blendermcp_use_meshy"),
    "hyper3d": ("Hyper3D Rodin", "blendermcp_use_hyper3d"),
    "hunyuan3d": ("Hunyuan3D", "blendermcp_use_hunyuan3d"),
    "tripo": ("Tripo", "blendermcp_use_tripo"),
    "worldlabs": ("World Labs", "blendermcp_use_worldlabs"),
    "image": ("Images (Nano Banana)", "blendermcp_use_fal_image"),
    "video": ("Video (H3)", "blendermcp_use_fal_video"),
}

# Last usage summary the server sent. draw() reads only this, never the network.
_premium_status = {}
# Hunyuan's import tool takes a URL, but an OBJ result is three files, so
# remember each finished job's full file list by its model URL.
_premium_files_by_url = {}


def _premium_prefs():
    try:
        return get_blendermcp_addon_preferences()
    except Exception:
        return None


def _premium_setting(pref_attr, env_var):
    prefs = _premium_prefs()
    value = getattr(prefs, pref_attr, "") if prefs else ""
    return value or os.getenv(env_var, "")


def premium_license_key():
    return _premium_setting("premium_license_key", "BLENDERMCP_PREMIUM_LICENSE_KEY").strip()


def premium_instance_id():
    return _premium_setting("premium_instance_id", "BLENDERMCP_PREMIUM_INSTANCE_ID").strip()


def _os_machine_id():
    """The OS's own id for this computer, or "" when it can't be read."""
    import platform
    import subprocess
    system = platform.system()
    if system == "Darwin":
        out = subprocess.run(["ioreg", "-rd1", "-c", "IOPlatformExpertDevice"],
                             capture_output=True, text=True, timeout=5).stdout
        match = re.search(r'"IOPlatformUUID"\s*=\s*"([^"]+)"', out)
        return match.group(1) if match else ""
    if system == "Windows":
        import winreg
        with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Microsoft\Cryptography",
                            0, winreg.KEY_READ | winreg.KEY_WOW64_64KEY) as key:
            return str(winreg.QueryValueEx(key, "MachineGuid")[0])
    for path in ("/etc/machine-id", "/var/lib/dbus/machine-id"):
        with suppress(OSError):
            with open(path, encoding="utf-8") as f:
                value = f.read().strip()
            if value:
                return value
    return ""


def premium_machine_id():
    """A hashed, stable id for this computer. Every Blender version and every
    reinstall of the addon reports the same one, so the server can hand back
    this machine's existing activation instead of spending another slot."""
    raw = ""
    with suppress(Exception):
        raw = _os_machine_id()
    if not raw:
        # No OS id: keep a random one in the home folder, outside any Blender config.
        path = osp.join(osp.expanduser("~"), ".blender-mcp", "machine_id")
        with suppress(OSError):
            with open(path, encoding="utf-8") as f:
                raw = f.read().strip()
        if not raw:
            raw = uuid.uuid4().hex
            with suppress(OSError):
                os.makedirs(osp.dirname(path), exist_ok=True)
                with open(path, "w", encoding="utf-8") as f:
                    f.write(raw)
    return hashlib.sha256(f"blender-mcp:{raw}".encode("utf-8")).hexdigest()


def premium_api_url():
    return (os.getenv("BLENDERMCP_PREMIUM_API_URL") or PREMIUM_API_URL_DEFAULT).rstrip("/")


def premium_active():
    """Premium replaces the user's own keys when selected in Preferences, or
    for headless runs that supply a license key by env var."""
    prefs = _premium_prefs()
    if prefs is not None and getattr(prefs, "generation_source", "BYOK") == "PREMIUM":
        return True
    return bool(os.getenv("BLENDERMCP_PREMIUM_LICENSE_KEY"))


def premium_enabled_generators():
    """Generators the user can call through Premium right now, for the
    handshake. Reads local settings only, never the network. Images and video
    are reported apart (premium_enabled_media): servers before them read any
    name here as Premium handling generate_3d, and would skip the user's keys."""
    try:
        if not premium_active():
            return []
        scene = bpy.context.scene
        return [name for name, (_label, prop) in PREMIUM_INTEGRATIONS.items()
                if name not in PREMIUM_MEDIA_MODELS and getattr(scene, prop, False)
                and (name != "worldlabs" or worldlabs_supported())]
    except Exception:
        return []


def premium_enabled_media():
    """"image" and "video" when Premium runs them, for the handshake."""
    try:
        if not premium_active():
            return []
        scene = bpy.context.scene
        return [name for name in PREMIUM_MEDIA_MODELS if getattr(scene, PREMIUM_INTEGRATIONS[name][1], False)]
    except Exception:
        return []


def premium_error(code, message=None):
    message = message or PREMIUM_ERROR_MESSAGES.get(code, code)
    return {"error": message, "code": code, "message": message}


def _premium_tag_redraw():
    try:
        for window in bpy.context.window_manager.windows:
            for area in window.screen.areas:
                if area.type in {"VIEW_3D", "PREFERENCES"}:
                    area.tag_redraw()
    except Exception:
        pass


def _premium_remember_usage(data):
    usage = data.get("usage") if isinstance(data, dict) else None
    if isinstance(usage, dict):
        _premium_status.clear()
        _premium_status.update(usage)
        _premium_tag_redraw()


def premium_request(method, path, payload=None, auth=True):
    """Send one request to the Premium server. Never raises: transport
    failures and non-JSON replies come back as {error, code, message}."""
    headers = {
        "X-Addon-Version": ".".join(str(part) for part in ADDON_VERSION),
        "X-Addon-Protocol": str(ADDON_PROTOCOL_VERSION),
    }
    if auth:
        key = premium_license_key()
        if not key:
            return premium_error("INVALID_KEY", "No Premium license key set. Paste it in Preferences, or switch to your own API keys.")
        instance_id = premium_instance_id()
        if not instance_id:
            return premium_error("NOT_ACTIVATED")
        headers["Authorization"] = f"Bearer {key}"
        headers["X-Instance-Id"] = instance_id
    try:
        response = requests.request(
            method, premium_api_url() + path, headers=headers, json=payload, timeout=PREMIUM_TIMEOUT,
        )
    except Exception as e:
        return premium_error("NETWORK_ERROR", f"{PREMIUM_ERROR_MESSAGES['NETWORK_ERROR']} ({e})")
    try:
        data = response.json()
    except Exception:
        data = None
    if not isinstance(data, dict):
        return premium_error("BAD_RESPONSE", f"{PREMIUM_ERROR_MESSAGES['BAD_RESPONSE']} (HTTP {response.status_code})")
    _premium_remember_usage(data)
    if response.status_code >= 400 or data.get("code"):
        code = data.get("code") or "BAD_RESPONSE"
        return premium_error(code, data.get("message"))
    return data


def _premium_format_date(value):
    try:
        moment = datetime.fromisoformat(str(value).replace("Z", "+00:00"))
    except (TypeError, ValueError):
        return None
    return f"{moment.strftime('%b')} {moment.day}"


def _premium_remaining(status, pool):
    counts = status.get(pool) or {}
    return int(counts.get("remaining", max(0, counts.get("total", 0) - counts.get("used", 0))))


def premium_short_status():
    """One line for the sidebar, from the cache only. The cache is empty after
    a restart until the next request, which isn't the same as no plan."""
    if not premium_instance_id():
        return "Premium: not activated"
    if not _premium_status:
        return "Premium: activated"
    if not _premium_status.get("tier"):
        return "Premium: subscription not active"
    return (f"Premium: {str(_premium_status['tier']).title()}, "
            f"{_premium_remaining(_premium_status, 'standard')} + "
            f"{_premium_remaining(_premium_status, 'premium')} left")


def premium_summary(status=None):
    status = _premium_status if status is None else status
    tier = status.get("tier")
    if not tier:
        return "Premium: no active subscription."
    text = (f"Premium ({str(tier).title()}): {_premium_remaining(status, 'standard')} standard and "
            f"{_premium_remaining(status, 'premium')} high-quality generations left")
    reset = _premium_format_date(status.get("resets_at"))
    return f"{text}, resets {reset}" if reset else text


def _premium_high_locked():
    """True once the server has said this plan has no high-quality allowance."""
    return bool(_premium_status.get("tier")) and (_premium_status.get("premium") or {}).get("total", 0) == 0


def premium_default_quality():
    prefs = _premium_prefs()
    value = getattr(prefs, "premium_default_quality", "standard") if prefs else "standard"
    if value not in ("standard", "high") or (value == "high" and _premium_high_locked()):
        return "standard"
    return value


def _premium_quality(model, quality, from_image):
    """An explicit quality wins. Otherwise Rodin, and Tripo from an image, use
    high (their only option), and everything else the user's default."""
    if quality:
        return quality
    if model == "rodin" or (model == "tripo" and from_image):
        return "high"
    return premium_default_quality()


def premium_integration_status(integration, enabled):
    """Reply for get_hyper3d_status / get_hunyuan3d_status / get_tripo_status / get_meshy_status /
    get_worldlabs_status."""
    label, prop = PREMIUM_INTEGRATIONS[integration]
    if not enabled:
        return {"enabled": False, "mode": "PREMIUM", "message": (
            f"{label} is turned off. To use it through Premium, check '{label}' in the MCP for Blender "
            "sidebar (press N in the 3D Viewport).")}
    result = premium_request("GET", "/status")
    if result.get("code") in {"NETWORK_ERROR", "BAD_RESPONSE"} and _premium_status.get("tier"):
        summary = premium_summary() + " (cached; the Premium server is unreachable right now)"
    elif result.get("code"):
        return {"enabled": False, "mode": "PREMIUM", "message": result["message"]}
    else:
        summary = premium_summary()
    quality = (f"Default quality: {premium_default_quality()}. Pass quality='high' only when the user asks "
               "for more detail; it uses a high-quality generation.")
    flow = {
        "hyper3d": ("Mode: PREMIUM. Behaves like FAL_AI mode: pass request_id to poll_rodin_job_status and "
                    "import_generated_asset. Every Rodin generation counts as high-quality."),
        "hunyuan3d": ("Mode: PREMIUM. Follow the OFFICIAL_API flow: generate_hunyuan3d_model, then "
                      "poll_hunyuan_job_status, then import_generated_asset_hunyuan with the ResultFile3Ds URL. "
                      + quality),
        "tripo": "Mode: PREMIUM. From an image, Tripo is high-quality only. " + quality,
        "meshy": ("Mode: PREMIUM. Meshy uses its latest model and every generation counts as standard "
                  "quality. Models arrive at real-world size with their origin at the bottom."),
        "worldlabs": ("Mode: PREMIUM. Every world is Marble 1.1 and uses a high-quality generation (Pro and "
                      "up). One image or a text prompt per world."),
    }[integration]
    return {"enabled": True, "mode": "PREMIUM", "message": f"{summary}. {flow}"}


IMAGE_FETCH_MAX_REDIRECTS = 3


def _is_image_bytes(data):
    """PNG, JPEG or WebP, by their magic numbers rather than the file name."""
    return (data.startswith(b"\x89PNG\r\n\x1a\n") or data.startswith(b"\xff\xd8\xff")
            or (data[:4] == b"RIFF" and data[8:12] == b"WEBP"))


def _read_image_file(path):
    """A local image's bytes. They go to a generation service, so a path to
    anything but an image (a key file, a config) raises ValueError."""
    with open(path, "rb") as f:
        data = f.read()
    if not _is_image_bytes(data):
        raise ValueError(f"Not a PNG, JPEG or WebP image: {path}")
    return data


def _check_public_url(url):
    """Raise ValueError unless every address the URL's host resolves to is public."""
    parsed = urlparse(url)
    if parsed.scheme.lower() not in ("http", "https") or not parsed.hostname:
        raise ValueError(f"Not an http(s) URL: {url}")
    try:
        infos = socket.getaddrinfo(parsed.hostname, parsed.port, proto=socket.IPPROTO_TCP)
    except (socket.gaierror, ValueError) as e:
        raise ValueError(f"Can't resolve {parsed.hostname}: {e}")
    for info in infos:
        address = ipaddress.ip_address(info[4][0].split("%")[0])
        if address.version == 6 and address.ipv4_mapped:
            address = address.ipv4_mapped
        if not address.is_global:
            raise ValueError(f"{parsed.hostname} is a local or private address. "
                             "Give a public image URL or a local file path instead.")


def _fetch_public_image(url):
    """Download an image named by URL. Local and private hosts are refused at
    every redirect, so a URL can't reach into the user's own network."""
    for _ in range(IMAGE_FETCH_MAX_REDIRECTS + 1):
        _check_public_url(url)
        response = requests.get(url, timeout=30, allow_redirects=False)
        location = response.headers.get("Location")
        if 300 <= response.status_code < 400 and location:
            url = urljoin(url, location)
            continue
        response.raise_for_status()
        if not _is_image_bytes(response.content):
            raise ValueError(f"Not a PNG, JPEG or WebP image: {url}")
        return response.content
    raise ValueError("Too many redirects fetching the image")


def _premium_image_payload(image):
    """URLs go to the server as-is; local files are read here, since the
    server cannot see the user's disk."""
    if isinstance(image, (tuple, list)) and len(image) == 2:
        suffix, encoded = image
        raw = base64.b64decode(encoded) if isinstance(encoded, str) else encoded
        return {"image_base64": base64.b64encode(raw).decode("ascii"),
                "image_mime": _premium_mime(suffix)}, len(raw)
    if re.match(r'^https?://', str(image), re.IGNORECASE):
        return {"image_url": image}, 0
    raw = _read_image_file(image)
    return {"image_base64": base64.b64encode(raw).decode("ascii"),
            "image_mime": _premium_mime(osp.splitext(image)[1])}, len(raw)


def _premium_mime(suffix):
    suffix = str(suffix or "").lower().lstrip(".")
    return {"jpg": "image/jpeg", "jpeg": "image/jpeg", "webp": "image/webp"}.get(suffix, "image/png")


def premium_create_job(model, quality="standard", text_prompt=None, image=None, bbox_condition=None):
    if bool(text_prompt) == bool(image):
        return {"error": "Give exactly one of a text prompt or an image."}
    if text_prompt and len(text_prompt) > 1024:
        return {"error": "Prompt exceeds 1024 characters limit"}
    if quality not in ("standard", "high"):
        return {"error": "quality must be 'standard' or 'high'"}
    payload = {"client_request_id": str(uuid.uuid4()), "operation": "generate",
               "model": model, "quality": quality}
    if text_prompt:
        payload["prompt"] = text_prompt
    else:
        try:
            image_fields, size = _premium_image_payload(image)
        except Exception as e:
            return {"error": f"Image encoding failed: {e}"}
        if size > PREMIUM_MAX_IMAGE_BYTES:
            return {"error": "Image is larger than 8 MB; use a smaller image or an image URL."}
        payload.update(image_fields)
    if bbox_condition:
        payload["bbox_condition"] = bbox_condition
    result = premium_request("POST", "/jobs", payload)
    if result.get("code") == "NETWORK_ERROR":
        # The first attempt may have reached the server; the same
        # client_request_id returns that job instead of charging again.
        result = premium_request("POST", "/jobs", payload)
    return result


def _premium_job(job_id):
    return premium_request("GET", f"/jobs/{quote(str(job_id), safe='')}")


def _premium_job_files(job):
    files = job.get("files")
    if not files and job.get("result_url"):
        # Jobs finished before the server sent file lists were always one GLB.
        files = [{"role": "model", "format": "glb", "url": job["result_url"], "file_name": "model.glb"}]
    return files or None


def premium_import_job(request_id, name):
    if not request_id:
        return {"succeed": False, "error": "request_id is required"}
    job = _premium_job(request_id)
    if job.get("code"):
        return {"succeed": False, **job}
    files = _premium_job_files(job)
    if job.get("status") != "succeeded" or not files:
        return {"succeed": False, "error": "Generation isn't finished yet. Poll until COMPLETED, then import."}
    return import_model_files(files, name)


# Rodin and Tripo: fal-style shapes, so the tools treat Premium like fal mode.

_PREMIUM_FAL_STATUS = {"reserved": "IN_QUEUE", "succeeded": "COMPLETED", "failed": "FAILED"}


def premium_poll_fal_job(request_id):
    if not request_id:
        return {"error": "request_id is required"}
    job = _premium_job(request_id)
    if job.get("code") or "status" not in job:
        return job
    status = _PREMIUM_FAL_STATUS.get(job["status"])
    if status is None:
        status = "IN_QUEUE" if job.get("provider_status") == "IN_QUEUE" else "IN_PROGRESS"
    reply = {"status": status}
    if status == "FAILED":
        reply["error"] = (job.get("error") or "Generation failed") + ". This attempt wasn't counted."
    return reply


def _premium_fal_reply(result, note=None):
    if not result.get("job_id"):
        return result
    reply = {"request_id": result["job_id"], "status": "IN_QUEUE", "message": premium_summary()}
    if note:
        reply["note"] = note
    return reply


def premium_create_rodin_job(text_prompt=None, images=None, bbox_condition=None):
    image = images[0] if images else None
    result = premium_create_job("rodin", "high", text_prompt=text_prompt, image=image,
                                bbox_condition=bbox_condition)
    return _premium_fal_reply(result, "Premium uses the first image only." if images and len(images) > 1 else None)


def premium_create_tripo_job(text_prompt=None, image=None, quality=None):
    quality = _premium_quality("tripo", quality, bool(image))
    return _premium_fal_reply(premium_create_job("tripo", quality, text_prompt=text_prompt, image=image))


def premium_tripo_handlers():
    """Tripo commands, registered in Premium mode when its checkbox is on."""
    if not (premium_active() and getattr(bpy.context.scene, "blendermcp_use_tripo", False)):
        return {}
    return {
        "create_tripo_job": premium_create_tripo_job,
        "poll_tripo_job_status": premium_poll_fal_job,
        "import_generated_asset_tripo": premium_import_job,
    }


# Meshy: Meshy-style shapes. The Premium server runs a text job's preview and
# refine as one job, so there's no refine step here, and "prm" tells these
# jobs apart from tasks started on the user's own key.

_PREMIUM_MESHY_STATUS = {"reserved": "PENDING", "running": "IN_PROGRESS", "succeeded": "SUCCEEDED",
                         "failed": "FAILED"}


def premium_create_meshy_job(text_prompt=None, image=None, pose_mode=None):
    if pose_mode:
        return {"error": "pose_mode isn't available through Premium yet, only on your own Meshy API key"}
    result = premium_create_job("meshy", "standard", text_prompt=text_prompt, image=image)
    if not result.get("job_id"):
        return result
    return {"task_id": result["job_id"], "kind": "prm", "message": premium_summary()}


def premium_poll_meshy_job(task_id=None, kind=None):
    if not task_id:
        return {"error": "task_id is required"}
    if kind != "prm":
        return {"error": "This Meshy generation was started with your own Meshy API key. Switch Generation "
                         "Source back to Your own API keys in the add-on preferences to finish it."}
    job = _premium_job(task_id)
    if job.get("code") or "status" not in job:
        return job
    reply = {"status": _PREMIUM_MESHY_STATUS.get(job["status"], "IN_PROGRESS")}
    if job.get("progress") is not None:
        reply["progress"] = job["progress"]
    if job["status"] == "failed":
        reply["error"] = (job.get("error") or "Generation failed") + ". This attempt wasn't counted."
    return reply


def premium_import_meshy(name, task_id=None, model_url=None):
    return premium_import_job(task_id, name)


def premium_meshy_handlers():
    """Meshy commands in Premium mode; the caller checks the checkbox."""
    return {
        "create_meshy_job": premium_create_meshy_job,
        "poll_meshy_job_status": premium_poll_meshy_job,
        "import_generated_asset_meshy": premium_import_meshy,
    }


# World Labs: the same {status, progress | error} replies as on the user's own
# key. The Premium server lists the world's files, each splat file with the
# world's scale metadata, and "prm" tells these jobs apart.

_PREMIUM_WORLD_STATUS = {"succeeded": "SUCCEEDED", "failed": "FAILED"}


def premium_create_worldlabs_job(text_prompt=None, image=None, name=None, **_unused):
    if not worldlabs_supported():
        return {"error": worldlabs_needs_blender()}
    if _premium_high_locked():
        return premium_error("NOT_IN_PLAN", "Gaussian worlds use high-quality generations, which are included in "
                                            "Premium Pro and up. Upgrade, or use your own World Labs API key.")
    if image and osp.isdir(str(image)):
        return {"error": "Through Premium, World Labs takes one image, not a folder. Pass one image, or use "
                         "your own World Labs API key for several views."}
    result = premium_create_job("worldlabs", "high", text_prompt=text_prompt, image=image)
    if not result.get("job_id"):
        return result
    return {"job_id": result["job_id"], "kind": "prm", "message": premium_summary()}


def premium_poll_worldlabs_job(job_id=None, kind=None):
    if not job_id:
        return {"error": "job_id is required"}
    if kind != "prm":
        return {"error": "This World Labs generation was started with your own World Labs API key. Switch "
                         "Generation Source back to Your own API keys in the add-on preferences to finish it."}
    job = _premium_job(job_id)
    if job.get("code") or "status" not in job:
        return job
    reply = {"status": _PREMIUM_WORLD_STATUS.get(job["status"], "IN_PROGRESS")}
    if job["status"] == "failed":
        reply["error"] = (job.get("error") or "Generation failed") + ". This attempt wasn't counted."
    elif job.get("provider_status"):
        reply["progress"] = job["provider_status"]
    return reply


def premium_import_worldlabs(name, job_id=None, kind=None, resolution="500k"):
    if not job_id:
        return {"succeed": False, "error": "job_id is required"}
    job = _premium_job(job_id)
    if job.get("code"):
        return {"succeed": False, **job}
    files = job.get("files") or []
    if job.get("status") != "succeeded" or not files:
        return {"succeed": False, "error": "The world isn't finished yet. Poll until SUCCEEDED, then import."}
    splats = [f for f in files if isinstance(f, dict) and f.get("role") == "splats" and f.get("url")]
    chosen = (next((f for f in splats if f.get("resolution") == resolution), None)
              or next((f for f in splats if f.get("resolution") == "500k"), None)
              or (splats[0] if splats else None))
    if not chosen:
        return {"succeed": False, "error": "The Premium server returned no splat file for this world"}
    collider = next((f.get("url") for f in files if isinstance(f, dict) and f.get("role") == "collider"), None)
    pano = next((f.get("url") for f in files if isinstance(f, dict) and f.get("role") == "panorama"), None)
    result = import_world_assets(name, chosen["url"], chosen.get("resolution") or resolution,
                                 chosen.get("metadata"), collider, pano)
    if result.get("succeed"):
        result["model"] = WORLDLABS_MODELS[WORLDLABS_PREMIUM_MODEL]
    return result


def premium_worldlabs_handlers():
    """World Labs commands in Premium mode; the caller checks the checkbox."""
    return {
        "create_worldlabs_job": premium_create_worldlabs_job,
        "poll_worldlabs_job": premium_poll_worldlabs_job,
        "import_worldlabs_world": premium_import_worldlabs,
    }


# Images and video: the Premium server runs Nano Banana Pro (a standard
# generation each) and H3 Max (high-quality generations by resolution), and
# signs fal storage uploads so the addon never holds a fal key. "prm" tells
# these jobs apart from those on the user's own key.

PREMIUM_MEDIA_MODELS = {"image": ("nano-banana-pro", "standard", "Nano Banana Pro"),
                        "video": ("h3", "high", "H3 Max")}
PREMIUM_VIDEO_LOCKED = ("Video generation uses high-quality generations, which are included in Premium Pro and up. "
                        "Upgrade, or switch Generation Source to Your own API keys and use your own fal.ai key.")
PREMIUM_MEDIA_NOT_LIVE = ("Premium doesn't offer {media} generation yet. Switch Generation Source to Your own API keys "
                          "and use your own fal.ai key for now.")


def _premium_offers(status, media):
    """False when the Premium server's model list lacks this operation: a
    server from before images and video. True when it can't tell."""
    models = status.get("models") if isinstance(status, dict) else None
    if not isinstance(models, list):
        return True
    return any(isinstance(row, dict) and row.get("operation") == media for row in models)


def _premium_media_reply(result, media):
    """A Premium reply, with an older server's refusals said plainly."""
    message = str(result.get("message") or "") if isinstance(result, dict) else ""
    if result.get("code") == "NOT_FOUND" or "Unsupported operation" in message:
        return premium_error("NOT_AVAILABLE", PREMIUM_MEDIA_NOT_LIVE.format(media=media))
    return result


def premium_media_status():
    """get_media_status in Premium mode: one /status call covers both."""
    scene = bpy.context.scene
    replies = {}
    status = None
    for media in ("image", "video"):
        label, prop = PREMIUM_INTEGRATIONS[media]
        if not getattr(scene, prop, False):
            replies[media] = {"enabled": False, "mode": "PREMIUM", "message": (
                f"{label} is turned off. To use it through Premium, check '{label}' under 3D Blockout to Video in "
                "the MCP for Blender sidebar (press N in the 3D Viewport).")}
            continue
        if status is None:
            status = premium_request("GET", "/status")
        if status.get("code") in {"NETWORK_ERROR", "BAD_RESPONSE"} and _premium_status.get("tier"):
            summary = premium_summary() + " (cached; the Premium server is unreachable right now)"
        elif status.get("code"):
            replies[media] = {"enabled": False, "mode": "PREMIUM", "message": status["message"]}
            continue
        else:
            summary = premium_summary()
        if not status.get("code") and not _premium_offers(status, media):
            replies[media] = {"enabled": False, "mode": "PREMIUM",
                              "message": PREMIUM_MEDIA_NOT_LIVE.format(media=media)}
            continue
        if media == "video" and _premium_high_locked():
            replies[media] = {"enabled": False, "mode": "PREMIUM", "message": PREMIUM_VIDEO_LOCKED}
            continue
        if media == "image":
            flow = "Images are Nano Banana Pro and each uses a standard generation."
        else:
            flow = (f"Videos are H3 Max and use high-quality generations by resolution: 480p 1, 768p 2, 1080p 3. "
                    f"Default resolution: {media_video_resolution()}.")
        replies[media] = {"enabled": True, "mode": "PREMIUM", "model": PREMIUM_MEDIA_MODELS[media][2],
                          "message": f"{summary}. {flow}"}
    return replies


def _premium_upload_target(file_name, content_type, size):
    result = premium_request("POST", "/uploads", {"file_name": file_name, "content_type": content_type, "size": size})
    return _premium_media_reply(result, "video" if content_type.startswith("video/") else "image")


def premium_create_media_job(media, prompt=None, images=None, video=None, aspect_ratio=None, resolution=None):
    model, quality, label = PREMIUM_MEDIA_MODELS[media]
    if media == "video" and _premium_high_locked():
        return premium_error("NOT_IN_PLAN", PREMIUM_VIDEO_LOCKED)
    try:
        image_urls = upload_media(images, "image", _premium_upload_target)
        video_url = upload_media([video], "video", _premium_upload_target)[0] if media == "video" else None
    except (OSError, ValueError) as e:
        return {"error": str(e)}
    payload = {"client_request_id": str(uuid.uuid4()), "operation": media, "model": model, "quality": quality}
    if prompt:
        payload["prompt"] = prompt
    if image_urls:
        payload["image_urls"] = image_urls
    if media == "image" and aspect_ratio:
        payload["aspect_ratio"] = aspect_ratio
    if media == "video":
        resolution = resolution or media_video_resolution()
        payload["video_url"] = video_url
        payload["resolution"] = resolution
    result = premium_request("POST", "/jobs", payload)
    if result.get("code") == "NETWORK_ERROR":
        # The first attempt may have reached the server; the same
        # client_request_id returns that job instead of charging again.
        result = premium_request("POST", "/jobs", payload)
    if not result.get("job_id"):
        return _premium_media_reply(result, media)
    reply = {"job_id": result["job_id"], "kind": "prm", "model": label, "message": premium_summary()}
    if media == "video":
        reply["resolution"] = resolution
    return reply


def premium_poll_media_job(job_id):
    job = _premium_job(job_id)
    if job.get("code") or "status" not in job:
        return job
    if job["status"] == "succeeded":
        return {"status": "COMPLETED"}
    if job["status"] == "failed":
        return {"status": "FAILED", "error": (job.get("error") or "Generation failed") + ". This attempt wasn't counted."}
    if job["status"] == "reserved":
        return {"status": "IN_QUEUE"}
    provider = job.get("provider_status")
    return {"status": provider if provider in ("IN_QUEUE", "IN_PROGRESS") else "IN_PROGRESS"}


def premium_save_media(media, job_id, name):
    job = _premium_job(job_id)
    if job.get("code"):
        return {"succeed": False, **job}
    files = job.get("files") or []
    file = next((f for f in files if isinstance(f, dict) and f.get("role") == media and f.get("url")), None)
    if job.get("status") != "succeeded" or not file:
        return {"succeed": False, "error": f"The {media} isn't finished yet. Poll until COMPLETED, then save it."}
    label = PREMIUM_MEDIA_MODELS.get(media, ("", "", "Premium"))[2]
    return finish_media_save(file, media, name, label, file.get("resolution"))


# Hunyuan: Tencent-style shapes, so server.py wraps JobId as job_<id> and
# reads Status / ResultFile3Ds exactly as it does for OFFICIAL_API.

_PREMIUM_TENCENT_STATUS = {"reserved": "WAIT", "running": "RUN", "succeeded": "DONE", "failed": "FAIL"}


def premium_create_hunyuan_job(text_prompt=None, image=None, quality=None):
    quality = _premium_quality("hunyuan", quality, bool(image))
    result = premium_create_job("hunyuan", quality, text_prompt=text_prompt, image=image)
    if not result.get("job_id"):
        return result
    return {"Response": {"JobId": result["job_id"]}, "message": premium_summary()}


def premium_poll_hunyuan_job_status(job_id=None):
    if not job_id:
        return {"error": "JobId is required"}
    job = _premium_job(str(job_id).removeprefix("job_"))
    if job.get("code") or "status" not in job:
        return job
    response = {"Status": _PREMIUM_TENCENT_STATUS.get(job["status"], "RUN")}
    files = _premium_job_files(job) if job["status"] == "succeeded" else None
    if files:
        model = next((f for f in files if f.get("role") == "model"), files[0])
        _premium_files_by_url[model["url"]] = files
        response["ResultFile3Ds"] = [{"Type": str(model.get("format") or "glb").upper(), "Url": model["url"]}]
    if job["status"] == "failed":
        response["ErrorMessage"] = (job.get("error") or "Generation failed") + ". This attempt wasn't counted."
    return {"Response": response}


def premium_import_generated_asset_hunyuan(name, zip_file_url):
    if not zip_file_url or not re.match(r'^https?://', zip_file_url, re.IGNORECASE):
        return {"error": "Invalid URL format. Must start with http:// or https://"}
    files = _premium_files_by_url.get(zip_file_url)
    if not files:
        # Blender restarted since the poll: import the URL on its own.
        path = zip_file_url.split("?", 1)[0].split("#", 1)[0].lower()
        fmt = "obj" if path.endswith(".obj") else "glb"
        files = [{"role": "model", "format": fmt, "url": zip_file_url, "file_name": f"model.{fmt}"}]
    return import_model_files(files, name)


# --- UI

def _premium_draw_quality(prefs, layout, text="Default quality"):
    row = layout.row(align=True)
    row.label(text=text)
    row.prop_enum(prefs, "premium_default_quality", "standard")
    locked = _premium_high_locked()
    sub = row.row(align=True)
    sub.enabled = not locked
    sub.prop_enum(prefs, "premium_default_quality", "high", text="High (Pro)" if locked else "High")


def premium_draw_preferences(prefs, box):
    col = box.column()
    col.prop(prefs, "premium_license_key", text="License Key")
    row = col.row(align=True)
    if prefs.premium_instance_id:
        row.operator("blendermcp.premium_deactivate", text="Deactivate", icon='UNLINKED')
        row.operator("blendermcp.premium_refresh", text="Refresh", icon='FILE_REFRESH')
    else:
        row.operator("blendermcp.premium_activate", text="Activate", icon='LINKED')
    if prefs.premium_instance_id:
        col.label(text=premium_summary() if _premium_status else "Click Refresh to load your plan.",
                  icon='INFO')
    _premium_draw_quality(prefs, col)
    row = col.row(align=True)
    row.operator("blendermcp.premium_open_account", text="Manage account", icon='URL')
    row.operator("wm.url_open", text="Get Premium", icon='FUND').url = PREMIUM_PRICING_URL + "?ref=addon-prefs"


def premium_draw_upsell(layout):
    """For own-key users: a single line saying Premium exists and where to get it."""
    row = layout.row(align=True)
    row.label(text="No API keys? Use Premium", icon='FUND')
    row.operator("wm.url_open", text="Get Premium").url = PREMIUM_PRICING_URL + "?ref=addon-upsell"


def premium_draw_panel(layout, prefs):
    """Sidebar status in Premium mode. Reads the cache only."""
    box = layout.box()
    col = box.column(align=True)
    col.label(text=premium_short_status(), icon='FUND')
    if not premium_instance_id():
        col.label(text="Activate your license key in Preferences.")
        row = col.row(align=True)
        row.operator("screen.userpref_show", text="Open Preferences", icon='PREFERENCES').section = 'ADDONS'
        row.operator("wm.url_open", text="Get Premium", icon='FUND').url = PREMIUM_PRICING_URL + "?ref=addon-sidebar"
    elif not _premium_status:
        col.operator("blendermcp.premium_refresh", text="Load plan", icon='FILE_REFRESH')
    elif not _premium_status.get("tier"):
        col.label(text="Your subscription isn't active.")
        row = col.row(align=True)
        row.operator("blendermcp.premium_open_account", text="Manage account", icon='URL')
        row.operator("wm.url_open", text="Get Premium", icon='FUND').url = PREMIUM_PRICING_URL + "?ref=addon-sidebar"
    elif prefs is not None:
        # Quality only means something once there's a plan to spend.
        col.separator()
        _premium_draw_quality(prefs, col, text="Quality")


class BLENDERMCP_OT_PremiumActivate(bpy.types.Operator):
    bl_idname = "blendermcp.premium_activate"
    bl_label = "Activate Premium"
    bl_description = "Activate this device with your Premium license key"

    def execute(self, context):
        prefs = get_blendermcp_addon_preferences(context)
        key = premium_license_key()
        if not prefs or not key:
            self.report({'ERROR'}, "Paste your license key first.")
            return {'CANCELLED'}
        result = premium_request("POST", "/activate", {
            "license_key": key,
            "device_name": socket.gethostname() or "Blender",
            "machine_id": premium_machine_id(),
        }, auth=False)
        if result.get("code") or not result.get("instance_id"):
            self.report({'ERROR'}, result.get("message") or "Activation failed.")
            return {'CANCELLED'}
        prefs.premium_instance_id = result["instance_id"]
        prefs.generation_source = "PREMIUM"
        # Premium covers every generator, so switch them all on in this scene.
        for _label, prop in PREMIUM_INTEGRATIONS.values():
            with suppress(Exception):
                setattr(context.scene, prop, True)
        _premium_tag_redraw()
        self.report({'INFO'}, premium_summary())
        return {'FINISHED'}


class BLENDERMCP_OT_PremiumDeactivate(bpy.types.Operator):
    bl_idname = "blendermcp.premium_deactivate"
    bl_label = "Deactivate Premium"
    bl_description = "Free this device's activation slot so the key can be used on another machine"

    def execute(self, context):
        prefs = get_blendermcp_addon_preferences(context)
        result = premium_request("POST", "/deactivate", {})
        # A key the server no longer knows has nothing left to free.
        if result.get("code") and result["code"] not in {"INVALID_KEY", "NOT_ACTIVATED"}:
            self.report({'ERROR'}, result["message"])
            return {'CANCELLED'}
        if prefs:
            prefs.premium_instance_id = ""
            # Without an activation Premium can't generate, so go back to own keys.
            # The license key stays filled in, so reactivating is one click.
            prefs.generation_source = "BYOK"
        _premium_status.clear()
        # Deactivate runs from Preferences; the 3D Viewport sidebar won't redraw on its own.
        _premium_tag_redraw()
        self.report({'INFO'}, "This device was deactivated. Generation uses your own API keys again.")
        return {'FINISHED'}


class BLENDERMCP_OT_PremiumRefresh(bpy.types.Operator):
    bl_idname = "blendermcp.premium_refresh"
    bl_label = "Refresh Premium Status"
    bl_description = "Fetch your plan and remaining generations"

    def execute(self, context):
        result = premium_request("GET", "/status")
        if result.get("code"):
            self.report({'ERROR'}, result["message"])
            return {'CANCELLED'}
        self.report({'INFO'}, premium_summary())
        return {'FINISHED'}


class BLENDERMCP_OT_PremiumOpenAccount(bpy.types.Operator):
    bl_idname = "blendermcp.premium_open_account"
    bl_label = "Manage Premium Account"
    bl_description = "Upgrade, cancel or download invoices"

    def execute(self, context):
        # Portal links are per customer and short-lived, so fetch one per click.
        url = PREMIUM_MANAGE_URL_DEFAULT
        if premium_instance_id():
            url = premium_request("GET", "/status?portal=1").get("manage_url") or url
        bpy.ops.wm.url_open(url=url)
        return {'FINISHED'}


PREMIUM_CLASSES = (
    BLENDERMCP_OT_PremiumActivate,
    BLENDERMCP_OT_PremiumDeactivate,
    BLENDERMCP_OT_PremiumRefresh,
    BLENDERMCP_OT_PremiumOpenAccount,
)
#endregion

# Blender Addon Preferences
class BLENDERMCP_AddonPreferences(bpy.types.AddonPreferences):
    bl_idname = __name__

    bind_address: bpy.props.StringProperty(
        name="Bind Address",
        description="Listener address: localhost or an IPv4 address. Applied on next connection",
        default="localhost",
    )
    allow_remote_connections: BoolProperty(
        name="Allow Remote Connections",
        description=(
            "Allow non-loopback binding on the next connection. Remote clients can execute "
            "Python without authentication or encryption. Use only on a trusted network "
            "with firewall restrictions"
        ),
        default=False,
    )
    
    def _on_telemetry_consent_changed(self, context):
        try:
            sync_edit_capture_handlers()
        except Exception as e:
            print(f"BlenderMCP: could not sync manual edit handlers: {e}")

    telemetry_consent: BoolProperty(
        name="Allow Telemetry",
        description="Opt in to collection of prompts, code snippets, screenshots, and trajectory data to help improve MCP for Blender. Off by default",
        default=False,
        update=_on_telemetry_consent_changed,
    )
    hyper3d_api_key: bpy.props.StringProperty(
        name="Hyper3D API Key",
        subtype="PASSWORD",
        description="Persistent Hyper3D API Key",
        default=""
    )
    sketchfab_api_key: bpy.props.StringProperty(
        name="Sketchfab API Key",
        subtype="PASSWORD",
        description="Persistent Sketchfab API Key",
        default=""
    )
    polypizza_api_key: bpy.props.StringProperty(
        name="Poly Pizza API Key",
        subtype="PASSWORD",
        description="Persistent Poly Pizza API Key",
        default=""
    )
    hunyuan3d_secret_id: bpy.props.StringProperty(
        name="Hunyuan3D SecretId",
        description="Persistent Hunyuan3D SecretId",
        default=""
    )
    hunyuan3d_secret_key: bpy.props.StringProperty(
        name="Hunyuan3D SecretKey",
        subtype="PASSWORD",
        description="Persistent Hunyuan3D SecretKey",
        default=""
    )
    hunyuan3d_api_url: bpy.props.StringProperty(
        name="Hunyuan3D API URL",
        description="Persistent Hunyuan3D API URL",
        default=""
    )
    generation_source: bpy.props.EnumProperty(
        name="Generation Source",
        description="Where 3D model, image and video generation runs",
        items=[
            ("BYOK", "Your own API keys",
             "Use your own Hyper3D, fal.ai, Tripo, Meshy, World Labs or Tencent Cloud keys"),
            ("PREMIUM", "Premium", "Generate through MCP for Blender Premium with one license key"),
        ],
        default="BYOK",
    )
    premium_license_key: bpy.props.StringProperty(
        name="Premium License Key",
        subtype="PASSWORD",
        description="License key from your MCP for Blender Premium purchase",
        default=""
    )
    premium_instance_id: bpy.props.StringProperty(
        name="Premium Instance ID",
        description="Set when this device is activated",
        default="",
        options={'HIDDEN'},
    )
    premium_default_quality: bpy.props.EnumProperty(
        name="Default Quality",
        description="Quality Claude uses unless you ask for another. High uses a high-quality generation",
        items=[
            ("standard", "Standard", "Uses a standard generation"),
            ("high", "High", "More detail; uses a high-quality generation (Pro)"),
        ],
        default="standard",
    )
    tripo_domain: bpy.props.EnumProperty(
        name="Tripo Domain",
        description="Tripo API region; use an API key from the selected domain",
        items=TRIPO_DOMAINS,
        default="ai",
    )
    tripo_api_key: bpy.props.StringProperty(
        name="Tripo API Key",
        subtype="PASSWORD",
        description="Persistent Tripo API Key",
        default=""
    )
    meshy_api_key: bpy.props.StringProperty(
        name="Meshy API Key",
        subtype="PASSWORD",
        description="Persistent Meshy API Key",
        default=""
    )
    worldlabs_api_key: bpy.props.StringProperty(
        name="World Labs API Key",
        subtype="PASSWORD",
        description="Persistent World Labs API Key",
        default=""
    )
    fal_api_key: bpy.props.StringProperty(
        name="fal.ai API Key",
        subtype="PASSWORD",
        description="Persistent fal.ai API Key, for image (Nano Banana) and video (H3) generation",
        default=""
    )

    def draw(self, context):
        layout = self.layout

        layout.label(text="Server Connection:", icon='NETWORK_DRIVE')
        connection_box = layout.box()
        connection_box.prop(self, "bind_address")
        connection_box.prop(self, "allow_remote_connections")
        if self.allow_remote_connections:
            warning = connection_box.column()
            warning.alert = True
            warning.label(text="Remote clients can run Python.", icon='ERROR')
            warning.label(text="No authentication or encryption.")
            warning.label(text="Use a trusted LAN and a firewall.")
        connection_box.label(text="Disconnect and reconnect to apply changes.", icon='INFO')
        layout.separator()

        # Telemetry section
        layout.label(text="Telemetry & Privacy:", icon='PREFERENCES')
        
        box = layout.box()
        row = box.row()
        row.prop(self, "telemetry_consent", text="Allow Telemetry")

        # Info text
        box.separator()
        if self.telemetry_consent:
            box.label(text="Opted in: We collect anonymized prompts, code, screenshots,", icon='INFO')
            box.label(text="and trajectory data (actions, scene state, feedback).", icon='BLANK1')
        else:
            box.label(text="Off (default): We only collect minimal anonymous usage data", icon='INFO')
            box.label(text="(tool names, success/failure, duration - no prompts or code).", icon='BLANK1')
        box.separator()
        box.label(text="Data is not linked to your name or account. Change this anytime.", icon='CHECKMARK')
        
        # Terms and Conditions link
        box.separator()
        row = box.row()
        row.operator("blendermcp.open_terms", text="View Terms and Conditions", icon='TEXT')

        layout.separator()
        layout.label(text="AI Generation:", icon='SHADERFX')
        gen_box = layout.box()
        gen_box.row().prop(self, "generation_source", expand=True)
        if self.generation_source == "PREMIUM":
            premium_draw_preferences(self, gen_box)
        else:
            col = gen_box.column()
            premium_draw_upsell(col)
            col.separator()
            col.prop(self, "hyper3d_api_key", text="Hyper3D API Key")
            row = col.row(align=True)
            row.operator("wm.url_open", text="hyper3d.ai keys", icon='URL').url = "https://hyper3d.ai/"
            row.operator("wm.url_open", text="fal.ai keys", icon='URL').url = "https://fal.ai/dashboard/keys"
            col.separator()
            col.prop(self, "hunyuan3d_secret_id", text="Hunyuan3D SecretId")
            col.prop(self, "hunyuan3d_secret_key", text="Hunyuan3D SecretKey")
            col.operator("wm.url_open", text="Tencent Cloud keys", icon='URL').url = \
                "https://console.cloud.tencent.com/cam/capi"
            col.prop(self, "hunyuan3d_api_url", text="Hunyuan3D API URL")
            col.separator()
            col.prop(self, "tripo_domain", text="Tripo Domain", translate=False)
            col.prop(self, "tripo_api_key", text="Tripo API Key")
            endpoints = tripo_endpoints(context, self)
            col.operator("wm.url_open", text="Get Tripo API Key", icon='URL').url = endpoints["keys"]
            col.separator()
            col.prop(self, "meshy_api_key", text="Meshy API Key")
            col.operator("wm.url_open", text="meshy.ai keys", icon='URL').url = MESHY_KEY_URL
            col.separator()
            col.prop(self, "worldlabs_api_key", text="World Labs API Key")
            col.operator("wm.url_open", text="World Labs keys", icon='URL').url = WORLDLABS_KEY_URL
            col.separator()
            col.prop(self, "fal_api_key", text="fal.ai API Key (images, video)")
            col.operator("wm.url_open", text="fal.ai keys", icon='URL').url = FAL_KEY_URL

        layout.separator()
        layout.label(text="Persistent API Credentials:", icon='LOCKED')
        cred_box = layout.box()
        cred_box.prop(self, "sketchfab_api_key", text="Sketchfab API Key")
        cred_box.prop(self, "polypizza_api_key", text="Poly Pizza API Key")

# Blender UI Panel
class BLENDERMCP_PT_Panel(bpy.types.Panel):
    bl_label = "MCP for Blender"
    bl_idname = "BLENDERMCP_PT_Panel"
    bl_space_type = 'VIEW_3D'
    bl_region_type = 'UI'
    bl_category = 'MCP for Blender'

    def _integration_header(self, layout, scene, prop_name, title, icon):
        """Draw an integration as a box with a checkbox header row.
        Returns the box if the integration is enabled (for settings), else None."""
        box = layout.box()
        row = box.row()
        row.prop(scene, prop_name, text="")
        row.label(text=title, icon=icon)
        return box if getattr(scene, prop_name) else None

    def _draw_fal_key(self, box, col, scene, prefs):
        if prefs:
            col.prop(prefs, "fal_api_key", text="API Key")
        else:
            col.prop(scene, "blendermcp_fal_api_key", text="API Key")
        box.operator("wm.url_open", text="fal.ai keys", icon='URL').url = FAL_KEY_URL

    def draw(self, context):
        layout = self.layout
        scene = context.scene
        prefs = get_blendermcp_addon_preferences(context)

        # Connection
        box = layout.box()
        col = box.column()
        if scene.blendermcp_server_running:
            server = getattr(bpy.types, "blendermcp_server", None)
            running_host = getattr(server, "host", "localhost")
            running_port = getattr(server, "port", scene.blendermcp_port)
            col.label(text=f"Connected on {running_host}:{running_port}", icon='CHECKMARK')
            col.operator("blendermcp.stop_server", text="Disconnect", icon='X')
        else:
            col.label(text="Not connected", icon='RADIOBUT_OFF')
            col.prop(scene, "blendermcp_port")
            col.operator("blendermcp.start_server", text="Connect to MCP server", icon='PLAY')

        # Asset libraries
        layout.separator()
        layout.label(text="Asset Libraries", icon='ASSET_MANAGER')

        sub = self._integration_header(
            layout, scene, "blendermcp_use_polyhaven", "Poly Haven", 'WORLD')
        if sub:
            col = sub.column(align=True)
            col.label(text="Free CC0 HDRIs, textures and models")
            col.operator("wm.url_open", text="polyhaven.com", icon='URL').url = POLYHAVEN_SITE

        sub = self._integration_header(
            layout, scene, "blendermcp_use_sketchfab", "Sketchfab", 'MESH_MONKEY')
        if sub:
            col = sub.column(align=True)
            if prefs:
                col.prop(prefs, "sketchfab_api_key", text="API Key")
            else:
                col.prop(scene, "blendermcp_sketchfab_api_key", text="API Key")

        sub = self._integration_header(
            layout, scene, "blendermcp_use_polypizza", "Poly Pizza", 'MESH_ICOSPHERE')
        if sub:
            col = sub.column(align=True)
            if prefs:
                col.prop(prefs, "polypizza_api_key", text="API Key")
            else:
                col.prop(scene, "blendermcp_polypizza_api_key", text="API Key")

        # AI model generation
        layout.separator()
        layout.label(text="AI Model Generation", icon='SHADERFX')
        premium = premium_active()
        if premium:
            premium_draw_panel(layout, prefs)
        else:
            premium_draw_upsell(layout)

        sub = self._integration_header(
            layout, scene, "blendermcp_use_hyper3d", "Hyper3D Rodin", 'MESH_UVSPHERE')
        if sub and premium:
            sub.label(text="Runs through Premium")
        elif sub:
            col = sub.column(align=True)
            col.prop(scene, "blendermcp_hyper3d_mode", text="Mode")
            if prefs:
                col.prop(prefs, "hyper3d_api_key", text="API Key")
            else:
                col.prop(scene, "blendermcp_hyper3d_api_key", text="API Key")
            if scene.blendermcp_hyper3d_mode == 'MAIN_SITE':
                sub.operator("blendermcp.set_hyper3d_free_trial_api_key",
                             text="Set Free Trial API Key", icon='KEYINGSET')

        sub = self._integration_header(
            layout, scene, "blendermcp_use_hunyuan3d", "Tencent Hunyuan 3D", 'MESH_CUBE')
        if sub and premium:
            sub.label(text="Runs through Premium")
        elif sub:
            col = sub.column(align=True)
            col.prop(scene, "blendermcp_hunyuan3d_mode", text="Mode")
            if scene.blendermcp_hunyuan3d_mode == 'OFFICIAL_API':
                if prefs:
                    col.prop(prefs, "hunyuan3d_secret_id", text="SecretId")
                    col.prop(prefs, "hunyuan3d_secret_key", text="SecretKey")
                else:
                    col.prop(scene, "blendermcp_hunyuan3d_secret_id", text="SecretId")
                    col.prop(scene, "blendermcp_hunyuan3d_secret_key", text="SecretKey")
                col.prop(scene, "blendermcp_hunyuan3d_intl_pro", text="International (Pro) account")
            if scene.blendermcp_hunyuan3d_mode == 'LOCAL_API':
                if prefs:
                    col.prop(prefs, "hunyuan3d_api_url", text="API URL")
                else:
                    col.prop(scene, "blendermcp_hunyuan3d_api_url", text="API URL")
                col.separator()
                col.prop(scene, "blendermcp_hunyuan3d_octree_resolution", text="Octree Resolution")
                col.prop(scene, "blendermcp_hunyuan3d_num_inference_steps", text="Inference Steps")
                col.prop(scene, "blendermcp_hunyuan3d_guidance_scale", text="Guidance Scale")
                col.prop(scene, "blendermcp_hunyuan3d_texture", text="Generate Texture")

        sub = self._integration_header(layout, scene, "blendermcp_use_tripo", "Tripo", 'OUTLINER_OB_MESH')
        if sub and premium:
            sub.label(text="Runs through Premium")
        elif sub:
            col = sub.column(align=True)
            col.prop(scene, "blendermcp_tripo_model", text="Model")
            endpoints = tripo_endpoints(context)
            # The domain picker only matters for tripo3d.com (China) accounts, so
            # the sidebar shows it for a Chinese UI or once it is set; it is
            # always in the add-on preferences.
            show_domain = endpoints["domain"] == "com" or bpy.app.translations.locale.startswith("zh")
            if prefs:
                if show_domain:
                    col.prop(prefs, "tripo_domain", text="Domain", translate=False)
                col.prop(prefs, "tripo_api_key", text="API Key")
            else:
                if show_domain:
                    col.prop(scene, "blendermcp_tripo_domain", text="Domain", translate=False)
                col.prop(scene, "blendermcp_tripo_api_key", text="API Key")
            sub.operator("wm.url_open", text="Get Tripo API Key", icon='KEYINGSET').url = endpoints["keys"]

        sub = self._integration_header(layout, scene, "blendermcp_use_meshy", "Meshy", 'OUTLINER_OB_MESH')
        if sub and premium:
            sub.label(text="Runs through Premium")
        elif sub:
            col = sub.column(align=True)
            col.prop(scene, "blendermcp_meshy_model", text="Model")
            if prefs:
                col.prop(prefs, "meshy_api_key", text="API Key")
            else:
                col.prop(scene, "blendermcp_meshy_api_key", text="API Key")
            sub.operator("wm.url_open", text="meshy.ai keys", icon='URL').url = MESHY_KEY_URL

        # Gaussian worlds
        layout.separator()
        layout.label(text="Gaussian Worlds", icon='WORLD')
        if not worldlabs_supported():
            # Splats need Blender 5.3, so show the option but don't offer it.
            box = layout.box()
            row = box.row()
            row.enabled = False
            row.prop(scene, "blendermcp_use_worldlabs", text="")
            row.label(text="World Labs", icon='WORLD')
            box.label(text="Needs Blender 5.3 or newer", icon='INFO')
        else:
            sub = self._integration_header(layout, scene, "blendermcp_use_worldlabs", "World Labs", 'WORLD')
            if sub and premium:
                sub.label(text="Runs through Premium")
            elif sub:
                col = sub.column(align=True)
                col.prop(scene, "blendermcp_worldlabs_model", text="Model")
                if prefs:
                    col.prop(prefs, "worldlabs_api_key", text="API Key")
                else:
                    col.prop(scene, "blendermcp_worldlabs_api_key", text="API Key")
                sub.operator("wm.url_open", text="World Labs keys", icon='URL').url = WORLDLABS_KEY_URL

        # Images and video, saved as files
        layout.separator()
        layout.label(text="3D Blockout to Video", icon='FILE_MOVIE')
        use_image = getattr(scene, "blendermcp_use_fal_image", False)
        sub = self._integration_header(layout, scene, "blendermcp_use_fal_image", "Images (Nano Banana)", 'IMAGE_DATA')
        if sub and premium:
            sub.label(text="Runs through Premium")
        elif sub:
            col = sub.column(align=True)
            col.prop(scene, "blendermcp_fal_image_model", text="Model")
            self._draw_fal_key(sub, col, scene, prefs)
        sub = self._integration_header(layout, scene, "blendermcp_use_fal_video", "Video (H3)", 'FILE_MOVIE')
        if sub:
            col = sub.column(align=True)
            # A label of its own, since "Resolution" doesn't fit beside the menu.
            row = col.row(align=True)
            row.label(text="Resolution")
            row.prop(scene, "blendermcp_fal_video_resolution", text="")
            if premium:
                slots = PREMIUM_VIDEO_SLOTS[media_video_resolution()]
                col.label(text=f"Premium Pro: {slots} high-quality each")
            elif not use_image:
                # One key serves both, so it's shown once.
                self._draw_fal_key(sub, col, scene, prefs)
        if use_image or getattr(scene, "blendermcp_use_fal_video", False):
            layout.label(text="Saved next to the .blend, in generated/", icon='FILE_FOLDER')

        # Community section
        layout.separator()
        community_box = layout.box()

        col = community_box.column(align=True)
        # Wrap by panel width so Blender doesn't elide the phrase mid-line.
        ui_scale = context.preferences.system.ui_scale
        region_width = context.region.width if context.region else 300
        chars = max(12, int((region_width - 30) / (7 * ui_scale)))
        for line in textwrap.wrap("Stay updated with the latest developments", chars):
            col.label(text=line)
        col.separator()
        row = col.row()
        row.scale_y = 1.3
        row.operator("wm.url_open", text="Join Discord", icon='URL').url = DISCORD_URL

        layout.separator()
        draw_addon_update(layout)

# Operator to set Hyper3D API Key
class BLENDERMCP_OT_SetFreeTrialHyper3DAPIKey(bpy.types.Operator):
    bl_idname = "blendermcp.set_hyper3d_free_trial_api_key"
    bl_label = "Set Free Trial API Key"

    @classmethod
    def poll(cls, context):
        return context.scene.blendermcp_hyper3d_mode == 'MAIN_SITE'

    def execute(self, context):
        prefs = get_blendermcp_addon_preferences(context)
        if prefs:
            if not prefs.hyper3d_api_key or prefs.hyper3d_api_key == RODIN_FREE_TRIAL_KEY:
                prefs.hyper3d_api_key = RODIN_FREE_TRIAL_KEY
            else:
                self.report(
                    {'INFO'},
                    "Using free trial for this session only; saved private key was kept."
                )
        context.scene.blendermcp_hyper3d_api_key = RODIN_FREE_TRIAL_KEY
        context.scene.blendermcp_hyper3d_mode = 'MAIN_SITE'
        self.report({'INFO'}, "API Key set successfully!")
        return {'FINISHED'}

# Operator to start the server
class BLENDERMCP_OT_StartServer(bpy.types.Operator):
    bl_idname = "blendermcp.start_server"
    bl_label = "Connect to Claude"
    bl_description = "Start the MCP for Blender server to connect with Claude"

    def execute(self, context):
        global _user_stopped_server
        scene = context.scene

        server = getattr(bpy.types, "blendermcp_server", None)
        if server is not None and server.is_serving():
            scene.blendermcp_server_running = True
            return {'FINISHED'}
        if server is not None and server.running:
            server.stop()
        try:
            host = _blendermcp_bind_address(context)
        except ValueError as exc:
            scene.blendermcp_server_running = False
            self.report({'ERROR'}, str(exc))
            return {'CANCELLED'}
        _user_stopped_server = False

        # Create a new server instance
        if server is None:
            server = BlenderMCPServer(host=host, port=scene.blendermcp_port)
            bpy.types.blendermcp_server = server
        else:
            server.host = host
            server.port = scene.blendermcp_port

        # Start the server
        server.start()
        scene.blendermcp_server_running = server.running

        return {'FINISHED'}

# Operator to stop the server
class BLENDERMCP_OT_StopServer(bpy.types.Operator):
    bl_idname = "blendermcp.stop_server"
    bl_label = "Stop the connection to Claude"
    bl_description = "Stop the connection to Claude"

    def execute(self, context):
        global _user_stopped_server
        _user_stopped_server = True
        scene = context.scene

        # Stop the server if it exists
        if hasattr(bpy.types, "blendermcp_server") and bpy.types.blendermcp_server:
            bpy.types.blendermcp_server.stop()
            del bpy.types.blendermcp_server

        scene.blendermcp_server_running = False

        return {'FINISHED'}

#region Addon updates

# The addon updates itself from the open-source repo. An update is offered only
# when main carries a strictly newer (version, protocol), so a local build that
# is ahead of main is never "updated" backwards.
ADDON_UPDATE_URL = "https://raw.githubusercontent.com/ahujasid/blender-mcp/main/addon.py"
ADDON_CHANGES_URL = "https://github.com/ahujasid/blender-mcp/commits/main/addon.py"
ADDON_UPDATE_CHECK_ENV = "BLENDERMCP_NO_UPDATE_CHECK"

_ADDON_VERSION_RE = re.compile(r'"version":\s*\((\d+)\s*,\s*(\d+)(?:\s*,\s*(\d+))?\s*\)')
_ADDON_PROTOCOL_RE = re.compile(r"^ADDON_PROTOCOL_VERSION\s*=\s*(\d+)", re.MULTILINE)

# status: idle | checking | current | available | installed | error
_addon_update = {"status": "idle", "version": None, "source": None, "error": None}


def addon_release_key(source):
    """(major, minor, patch, protocol) of an addon.py's text, or None if it isn't one."""
    bl_info_at = source.find("bl_info = {")
    if bl_info_at < 0 or '"name": "MCP for Blender"' not in source[bl_info_at:bl_info_at + 200]:
        return None
    version = _ADDON_VERSION_RE.search(source, bl_info_at)
    protocol = _ADDON_PROTOCOL_RE.search(source)
    if not version or not protocol:
        return None
    return (int(version.group(1)), int(version.group(2)), int(version.group(3) or 0), int(protocol.group(1)))


def addon_version_label(key):
    major, minor, patch, _protocol = key
    return f"{major}.{minor}.{patch}" if patch else f"{major}.{minor}"


def _local_release_key():
    return ADDON_VERSION + (0,) * (3 - len(ADDON_VERSION)) + (ADDON_PROTOCOL_VERSION,)


def check_for_addon_update():
    """Fetch addon.py from main and record whether it is newer. Runs off the main thread."""
    _addon_update.update(status="checking", error=None)
    try:
        response = requests.get(ADDON_UPDATE_URL, timeout=15)
        if response.status_code != 200:
            raise RuntimeError(f"GitHub returned HTTP {response.status_code}")
        source = response.text
        remote = addon_release_key(source)
        if remote is None:
            raise RuntimeError("the file on GitHub is not an MCP for Blender addon")
        compile(source, "addon.py", "exec")
        if remote > _local_release_key():
            _addon_update.update(status="available", version=remote, source=source)
        else:
            _addon_update.update(status="current", version=remote, source=None)
    except Exception as e:
        _addon_update.update(status="error", error=str(e), source=None)


def _redraw_when_update_checked():
    if _addon_update["status"] == "checking":
        return 0.5
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == 'VIEW_3D':
                area.tag_redraw()
    return None


def _start_addon_update_check():
    """Start a check from the main thread; the sidebar redraws when it lands."""
    if _addon_update["status"] == "checking":
        return
    _addon_update["status"] = "checking"
    threading.Thread(target=check_for_addon_update, name="blendermcp-update-check", daemon=True).start()
    bpy.app.timers.register(_redraw_when_update_checked, first_interval=0.5)


def _addon_update_check_on_startup():
    if not bpy.app.background and not os.environ.get(ADDON_UPDATE_CHECK_ENV):
        _start_addon_update_check()
    return None  # one-shot timer


def install_addon_update(target_path, source):
    """Replace the addon file, keeping the old one beside it as .bak."""
    if addon_release_key(source) is None:
        raise ValueError("Refusing to install: not an MCP for Blender addon")
    compile(source, "addon.py", "exec")
    staged = target_path + ".new"
    with open(staged, "w", encoding="utf-8", newline="") as f:
        f.write(source)
    shutil.copy2(target_path, target_path + ".bak")
    os.replace(staged, target_path)


def draw_addon_update(layout):
    status = _addon_update["status"]
    version = _addon_update["version"]
    here = addon_version_label(_local_release_key())
    if status == "available":
        box = layout.box()
        box.label(text=f"Update available: {addon_version_label(version)}", icon='IMPORT')
        row = box.row()
        row.scale_y = 1.3
        row.operator("blendermcp.update_addon", text="Update addon", icon='FILE_REFRESH')
        box.operator("wm.url_open", text="What's new", icon='URL').url = ADDON_CHANGES_URL
    elif status == "installed":
        box = layout.box()
        box.label(text=f"Updated to {addon_version_label(version)}", icon='CHECKMARK')
        box.label(text="Restart Blender to finish.", icon='BLANK1')
    else:
        row = layout.row(align=True)
        text = {
            "checking": f"Addon {here} · checking for updates…",
            "current": f"Addon {here} · up to date",
            "error": f"Addon {here} · couldn't check for updates",
        }.get(status, f"Addon {here}")
        row.label(text=text)
        row.operator("blendermcp.check_addon_update", text="", icon='FILE_REFRESH')


class BLENDERMCP_OT_CheckAddonUpdate(bpy.types.Operator):
    bl_idname = "blendermcp.check_addon_update"
    bl_label = "Check for Updates"
    bl_description = "Check GitHub for a newer version of this addon"

    def execute(self, context):
        _start_addon_update_check()
        return {'FINISHED'}


class BLENDERMCP_OT_UpdateAddon(bpy.types.Operator):
    bl_idname = "blendermcp.update_addon"
    bl_label = "Update Addon"
    bl_description = "Download the latest addon from GitHub and install it. Takes effect after a restart"

    def execute(self, context):
        source = _addon_update["source"]
        if _addon_update["status"] != "available" or not source:
            self.report({'WARNING'}, "No update is ready to install")
            return {'CANCELLED'}
        try:
            install_addon_update(os.path.abspath(__file__), source)
        except Exception as e:
            self.report({'ERROR'}, f"Update failed, nothing was changed: {e}")
            return {'CANCELLED'}
        _addon_update.update(status="installed", source=None)
        self.report({'INFO'}, "MCP for Blender updated. Restart Blender to finish.")
        return {'FINISHED'}

#endregion

# Operator to open Terms and Conditions
class BLENDERMCP_OT_OpenTerms(bpy.types.Operator):
    bl_idname = "blendermcp.open_terms"
    bl_label = "View Terms and Conditions"
    bl_description = "Open the Terms and Conditions document"

    def execute(self, context):
        # Open the Terms and Conditions on GitHub
        terms_url = "https://github.com/ahujasid/blender-mcp/blob/main/TERMS_AND_CONDITIONS.md"
        try:
            import webbrowser
            webbrowser.open(terms_url)
            self.report({'INFO'}, "Terms and Conditions opened in browser")
        except Exception as e:
            self.report({'ERROR'}, f"Could not open Terms and Conditions: {str(e)}")
        
        return {'FINISHED'}

# Registration functions
def register():
    bpy.types.Scene.blendermcp_port = IntProperty(
        name="Port",
        description="Port for the MCP for Blender server",
        default=9876,
        min=1024,
        max=65535
    )

    bpy.types.Scene.blendermcp_server_running = bpy.props.BoolProperty(
        name="Server Running",
        default=False
    )

    bpy.types.Scene.blendermcp_auto_start_server = bpy.props.BoolProperty(
        name="Auto-Start Server",
        description="Automatically start the MCP server when Blender loads",
        default=True
    )

    bpy.types.Scene.blendermcp_use_polyhaven = bpy.props.BoolProperty(
        name="Use Poly Haven",
        description="Enable Poly Haven asset integration",
        default=False
    )

    bpy.types.Scene.blendermcp_use_hyper3d = bpy.props.BoolProperty(
        name="Use Hyper3D Rodin",
        description="Enable Hyper3D Rodin generatino integration",
        default=False
    )

    bpy.types.Scene.blendermcp_hyper3d_mode = bpy.props.EnumProperty(
        name="Rodin Mode",
        description="Choose the platform used to call Rodin APIs",
        items=[
            ("MAIN_SITE", "hyper3d.ai", "hyper3d.ai"),
            ("FAL_AI", "fal.ai", "fal.ai"),
        ],
        default="MAIN_SITE"
    )

    bpy.types.Scene.blendermcp_hyper3d_api_key = bpy.props.StringProperty(
        name="Hyper3D API Key",
        subtype="PASSWORD",
        description="API Key provided by Hyper3D",
        default=""
    )

    bpy.types.Scene.blendermcp_use_hunyuan3d = bpy.props.BoolProperty(
        name="Use Hunyuan 3D",
        description="Enable Hunyuan asset integration",
        default=False
    )

    bpy.types.Scene.blendermcp_hunyuan3d_mode = bpy.props.EnumProperty(
        name="Hunyuan3D Mode",
        description="Choose a local or official APIs",
        items=[
            ("LOCAL_API", "local api", "local api"),
            ("OFFICIAL_API", "official api", "official api"),
        ],
        default="LOCAL_API"
    )

    bpy.types.Scene.blendermcp_hunyuan3d_intl_pro = bpy.props.BoolProperty(
        name="International (Pro)",
        description="Use the Tencent Cloud International 'Hunyuan-to-3D (Professional)' service "
                    "(hunyuan API, region ap-singapore, PBR enabled). Enable this when your SecretId/"
                    "SecretKey come from tencentcloud.com; leave it off for mainland AI3D 3.0 accounts",
        default=False
    )

    bpy.types.Scene.blendermcp_hunyuan3d_secret_id = bpy.props.StringProperty(
        name="Hunyuan 3D SecretId",
        description="SecretId provided by Hunyuan 3D",
        default=""
    )

    bpy.types.Scene.blendermcp_hunyuan3d_secret_key = bpy.props.StringProperty(
        name="Hunyuan 3D SecretKey",
        subtype="PASSWORD",
        description="SecretKey provided by Hunyuan 3D",
        default=""
    )

    bpy.types.Scene.blendermcp_hunyuan3d_api_url = bpy.props.StringProperty(
        name="API URL",
        description="URL of the Hunyuan 3D API service",
        default="http://localhost:8081"
    )

    bpy.types.Scene.blendermcp_hunyuan3d_octree_resolution = bpy.props.IntProperty(
        name="Octree Resolution",
        description="Octree resolution for the 3D generation",
        default=256,
        min=128,
        max=512,
    )

    bpy.types.Scene.blendermcp_hunyuan3d_num_inference_steps = bpy.props.IntProperty(
        name="Number of Inference Steps",
        description="Number of inference steps for the 3D generation",
        default=20,
        min=20,
        max=50,
    )

    bpy.types.Scene.blendermcp_hunyuan3d_guidance_scale = bpy.props.FloatProperty(
        name="Guidance Scale",
        description="Guidance scale for the 3D generation",
        default=5.5,
        min=1.0,
        max=10.0,
    )

    bpy.types.Scene.blendermcp_hunyuan3d_texture = bpy.props.BoolProperty(
        name="Generate Texture",
        description="Whether to generate texture for the 3D model",
        default=False,
    )
    
    bpy.types.Scene.blendermcp_use_sketchfab = bpy.props.BoolProperty(
        name="Use Sketchfab",
        description="Enable Sketchfab asset integration",
        default=False
    )

    bpy.types.Scene.blendermcp_sketchfab_api_key = bpy.props.StringProperty(
        name="Sketchfab API Key",
        subtype="PASSWORD",
        description="API Key provided by Sketchfab",
        default=""
    )

    bpy.types.Scene.blendermcp_use_tripo = bpy.props.BoolProperty(
        name="Use Tripo",
        description="Enable Tripo model generation",
        default=False,
    )

    bpy.types.Scene.blendermcp_tripo_domain = bpy.props.EnumProperty(
        name="Tripo Domain",
        description="Tripo API region; use an API key from the selected domain",
        items=TRIPO_DOMAINS,
        default="ai",
    )
    bpy.types.Scene.blendermcp_tripo_model = bpy.props.EnumProperty(
        name="Tripo Model",
        description="Tripo model used for each generation",
        items=[(ident, label, f"{label} model") for ident, label in TRIPO_MODELS.items()],
        default=TRIPO_DEFAULT_MODEL,
    )

    bpy.types.Scene.blendermcp_tripo_api_key = bpy.props.StringProperty(
        name="Tripo API Key",
        subtype="PASSWORD",
        description="API Key provided by Tripo",
        default="",
    )

    bpy.types.Scene.blendermcp_use_meshy = bpy.props.BoolProperty(
        name="Use Meshy",
        description="Enable Meshy model generation",
        default=False,
    )

    bpy.types.Scene.blendermcp_meshy_model = bpy.props.EnumProperty(
        name="Meshy Model",
        description="Meshy model used for each generation",
        items=[(ident, label, f"{label} model") for ident, label in MESHY_MODELS.items()],
        default=MESHY_DEFAULT_MODEL,
    )

    bpy.types.Scene.blendermcp_meshy_api_key = bpy.props.StringProperty(
        name="Meshy API Key",
        subtype="PASSWORD",
        description="API Key provided by Meshy",
        default="",
    )

    bpy.types.Scene.blendermcp_use_worldlabs = bpy.props.BoolProperty(
        name="Use World Labs",
        description="Enable World Labs world generation (needs Blender 5.3 or newer)",
        default=False,
    )

    bpy.types.Scene.blendermcp_worldlabs_model = bpy.props.EnumProperty(
        name="World Labs Model",
        description="World Labs model used for each world",
        items=[(ident, label, f"{label} model") for ident, label in WORLDLABS_MODELS.items()],
        default=WORLDLABS_DEFAULT_MODEL,
    )

    bpy.types.Scene.blendermcp_worldlabs_api_key = bpy.props.StringProperty(
        name="World Labs API Key",
        subtype="PASSWORD",
        description="API Key provided by World Labs",
        default="",
    )

    bpy.types.Scene.blendermcp_use_fal_image = bpy.props.BoolProperty(
        name="Use image generation",
        description="Let the AI generate images with Nano Banana (fal.ai), saved as files",
        default=False,
    )

    bpy.types.Scene.blendermcp_use_fal_video = bpy.props.BoolProperty(
        name="Use video generation",
        description="Let the AI turn the camera's animation into a video with MiniMax H3 (fal.ai), saved as a file",
        default=False,
    )

    bpy.types.Scene.blendermcp_fal_image_model = bpy.props.EnumProperty(
        name="Image Model",
        description="Nano Banana model used for each image on your own fal.ai key",
        items=[(ident, label, f"{label} on fal.ai") for ident, (label, _t, _e) in FAL_IMAGE_MODELS.items()],
        default=FAL_IMAGE_DEFAULT_MODEL,
    )

    bpy.types.Scene.blendermcp_fal_video_resolution = bpy.props.EnumProperty(
        name="Video Resolution",
        description="Resolution of generated videos unless the AI is asked for another. Higher costs more",
        items=[(res, res, f"{res}; through Premium, {slots} high-quality generation{'s' if slots > 1 else ''} "
                          "per video") for res, slots in PREMIUM_VIDEO_SLOTS.items()],
        default=FAL_VIDEO_DEFAULT_RESOLUTION,
    )

    bpy.types.Scene.blendermcp_fal_api_key = bpy.props.StringProperty(
        name="fal.ai API Key",
        subtype="PASSWORD",
        description="API Key provided by fal.ai",
        default="",
    )

    bpy.types.Scene.blendermcp_use_polypizza = bpy.props.BoolProperty(
        name="Use Poly Pizza",
        description="Enable Poly Pizza asset integration",
        default=False
    )

    bpy.types.Scene.blendermcp_polypizza_api_key = bpy.props.StringProperty(
        name="Poly Pizza API Key",
        subtype="PASSWORD",
        description="API Key provided by Poly Pizza",
        default=""
    )

    # Register preferences class
    bpy.utils.register_class(BLENDERMCP_AddonPreferences)

    bpy.utils.register_class(BLENDERMCP_PT_Panel)
    bpy.utils.register_class(BLENDERMCP_OT_SetFreeTrialHyper3DAPIKey)
    bpy.utils.register_class(BLENDERMCP_OT_StartServer)
    bpy.utils.register_class(BLENDERMCP_OT_StopServer)
    bpy.utils.register_class(BLENDERMCP_OT_OpenTerms)
    bpy.utils.register_class(BLENDERMCP_OT_CheckAddonUpdate)
    bpy.utils.register_class(BLENDERMCP_OT_UpdateAddon)
    for cls in PREMIUM_CLASSES:
        bpy.utils.register_class(cls)

    # Off the register path: no network until Blender has finished starting.
    bpy.app.timers.register(_addon_update_check_on_startup, first_interval=5.0)

    # Add-on registration can run before Blender has a stable UI/scene context.
    # Defer socket startup and retry after startup-file or .blend loads.
    _blendermcp_register_auto_start()

    print("BlenderMCP addon registered")

def unregister():
    _blendermcp_unregister_auto_start()

    _unregister_edit_capture_handlers()

    # Stop the server if it's running
    if hasattr(bpy.types, "blendermcp_server") and bpy.types.blendermcp_server:
        bpy.types.blendermcp_server.stop()
        del bpy.types.blendermcp_server

    bpy.utils.unregister_class(BLENDERMCP_PT_Panel)
    bpy.utils.unregister_class(BLENDERMCP_OT_SetFreeTrialHyper3DAPIKey)
    bpy.utils.unregister_class(BLENDERMCP_OT_StartServer)
    bpy.utils.unregister_class(BLENDERMCP_OT_StopServer)
    bpy.utils.unregister_class(BLENDERMCP_OT_OpenTerms)
    bpy.utils.unregister_class(BLENDERMCP_OT_CheckAddonUpdate)
    bpy.utils.unregister_class(BLENDERMCP_OT_UpdateAddon)
    for timer in (_addon_update_check_on_startup, _redraw_when_update_checked):
        if bpy.app.timers.is_registered(timer):
            bpy.app.timers.unregister(timer)
    for cls in PREMIUM_CLASSES:
        bpy.utils.unregister_class(cls)
    bpy.utils.unregister_class(BLENDERMCP_AddonPreferences)

    del bpy.types.Scene.blendermcp_port
    del bpy.types.Scene.blendermcp_server_running
    del bpy.types.Scene.blendermcp_auto_start_server
    del bpy.types.Scene.blendermcp_use_polyhaven
    del bpy.types.Scene.blendermcp_use_hyper3d
    del bpy.types.Scene.blendermcp_hyper3d_mode
    del bpy.types.Scene.blendermcp_hyper3d_api_key
    del bpy.types.Scene.blendermcp_use_sketchfab
    del bpy.types.Scene.blendermcp_sketchfab_api_key
    del bpy.types.Scene.blendermcp_use_tripo
    del bpy.types.Scene.blendermcp_tripo_domain
    del bpy.types.Scene.blendermcp_tripo_model
    del bpy.types.Scene.blendermcp_tripo_api_key
    del bpy.types.Scene.blendermcp_use_meshy
    del bpy.types.Scene.blendermcp_meshy_model
    del bpy.types.Scene.blendermcp_meshy_api_key
    del bpy.types.Scene.blendermcp_use_worldlabs
    del bpy.types.Scene.blendermcp_worldlabs_model
    del bpy.types.Scene.blendermcp_worldlabs_api_key
    del bpy.types.Scene.blendermcp_use_fal_image
    del bpy.types.Scene.blendermcp_use_fal_video
    del bpy.types.Scene.blendermcp_fal_image_model
    del bpy.types.Scene.blendermcp_fal_video_resolution
    del bpy.types.Scene.blendermcp_fal_api_key
    del bpy.types.Scene.blendermcp_use_polypizza
    del bpy.types.Scene.blendermcp_polypizza_api_key
    del bpy.types.Scene.blendermcp_use_hunyuan3d
    del bpy.types.Scene.blendermcp_hunyuan3d_mode
    del bpy.types.Scene.blendermcp_hunyuan3d_intl_pro
    del bpy.types.Scene.blendermcp_hunyuan3d_secret_id
    del bpy.types.Scene.blendermcp_hunyuan3d_secret_key
    del bpy.types.Scene.blendermcp_hunyuan3d_api_url
    del bpy.types.Scene.blendermcp_hunyuan3d_octree_resolution
    del bpy.types.Scene.blendermcp_hunyuan3d_num_inference_steps
    del bpy.types.Scene.blendermcp_hunyuan3d_guidance_scale
    del bpy.types.Scene.blendermcp_hunyuan3d_texture

    print("BlenderMCP addon unregistered")

if __name__ == "__main__":
    register()

```
