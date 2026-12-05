window.OpenDirectory = window.OpenDirectory || {};
window.OpenDirectory.image = window.OpenDirectory.image || {};

window.OpenDirectory.image.resizeToMaxBytes = async (inputBytes, maxBytes) => {
    if (!(inputBytes instanceof Uint8Array)) {
        return inputBytes;
    }

    if (inputBytes.byteLength <= maxBytes) {
        return inputBytes;
    }

    const inputBlob = new Blob([inputBytes]);
    const bitmap = await createImageBitmap(inputBlob);

    const canvas = document.createElement("canvas");
    const context = canvas.getContext("2d");
    if (!context) {
        return inputBytes;
    }

    let scale = 1;
    let quality = 0.92;
    let outputBlob = inputBlob;

    while (true) {
        canvas.width = Math.max(1, Math.floor(bitmap.width * scale));
        canvas.height = Math.max(1, Math.floor(bitmap.height * scale));

        context.clearRect(0, 0, canvas.width, canvas.height);
        context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);

        outputBlob = await new Promise((resolve) => {
            canvas.toBlob((blob) => resolve(blob || inputBlob), "image/jpeg", quality);
        });

        if (outputBlob.size <= maxBytes) {
            break;
        }

        if (quality > 0.55) {
            quality -= 0.08;
            continue;
        }

        scale *= 0.85;
        if (scale < 0.25) {
            break;
        }
    }

    const outputBytes = new Uint8Array(await outputBlob.arrayBuffer());
    return outputBytes.byteLength <= maxBytes ? outputBytes : inputBytes;
};
