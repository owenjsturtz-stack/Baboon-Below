package com.baboonbelow.camera;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.net.Uri;
import android.os.Environment;
import android.provider.MediaStore;
import java.io.OutputStream;

/** Puts photos of the film camera into the picture folder of the headset. Android lets every app add its own pictures, so no permission is needed. */
public final class Gallery {
    private Gallery() { }

    /** Returns "" when the photo is saved, otherwise what went wrong. */
    public static String addPhoto(Activity app, byte[] jpg, String name, String album) {
        ContentResolver files = app.getContentResolver();
        Uri photo = null;
        try {
            ContentValues v = new ContentValues();
            v.put(MediaStore.MediaColumns.DISPLAY_NAME, name);
            v.put(MediaStore.MediaColumns.MIME_TYPE, "image/jpeg");
            v.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_PICTURES + "/" + album);
            v.put(MediaStore.MediaColumns.IS_PENDING, 1);
            photo = files.insert(MediaStore.Images.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY), v);
            if (photo == null) return "the headset did not give a place for the photo";
            try (OutputStream out = files.openOutputStream(photo)) {
                if (out == null) throw new java.io.IOException("the photo could not be opened");
                out.write(jpg);
            }
            v.clear();
            v.put(MediaStore.MediaColumns.IS_PENDING, 0);
            files.update(photo, v, null, null);
            return "";
        } catch (Exception e) {
            if (photo != null) try { files.delete(photo, null, null); } catch (Exception ignored) { }
            return e.getClass().getSimpleName() + ": " + e.getMessage();
        }
    }
}
