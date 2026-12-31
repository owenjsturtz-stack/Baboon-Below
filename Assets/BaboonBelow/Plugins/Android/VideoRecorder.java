package com.baboonbelow.camera;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.media.Image;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaFormat;
import android.media.MediaMetadataRetriever;
import android.media.MediaMuxer;
import android.net.Uri;
import android.os.Environment;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.ParcelFileDescriptor;
import android.provider.MediaStore;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.atomic.AtomicIntegerArray;

/**
 * Turns the pictures and the sound of the film camera into an mp4 file in Movies/Baboon Below.
 * All the work happens on a thread of its own, so the game does not wait for it. The file stays on the headset.
 */
public final class VideoRecorder {
    private static final String ALBUM = "Baboon Below";
    private static final int SOUND_BITS = 192000;
    private static final long WAIT = 10000;

    private final Activity app;
    private final int width, height, fps, bits, rate;
    private final String name;
    private final ByteBuffer[] papers = new ByteBuffer[8];
    private final AtomicIntegerArray inUse = new AtomicIntegerArray(8);
    private final HandlerThread thread = new HandlerThread("Baboon Below video");
    private Handler work;
    private volatile String state = "starting";
    private volatile boolean stopping;

    private MediaCodec video, sound;
    private MediaMuxer file;
    private ParcelFileDescriptor handle;
    private Uri place;
    private int videoTrack = -1, soundTrack = -1, pictures, channels;
    private boolean writing;
    private long lastVideo = -1, lastSound = -1;

    private static final class Piece { ByteBuffer data; MediaCodec.BufferInfo info; boolean isVideo; }
    /** Finished pieces that wait until the file knows both the picture and the sound. */
    private final List<Piece> early = new ArrayList<>();

    public VideoRecorder(Activity app, int width, int height, int fps, int bits, int rate, String name) {
        this.app = app; this.width = width; this.height = height; this.fps = fps; this.bits = bits; this.rate = rate; this.name = name;
    }

    // ---------- called by the game

    /** Memory of the game that holds one finished picture (NV12). */
    public void paper(int i, ByteBuffer b) { papers[i] = b.order(ByteOrder.nativeOrder()); }
    public boolean free(int i) { return inUse.get(i) == 0; }
    /** "starting", "filming", "saving", "done: where", "failed: why" */
    public String state() { return state; }

    public void start() {
        thread.start();
        work = new Handler(thread.getLooper());
        work.post(() -> { try { open(); state = "filming"; } catch (Throwable e) { fail(e); } });
    }
    public void picture(int i, long time) {
        inUse.set(i, 1);
        if (!work.post(() -> { try { if (alive()) addPicture(i, time); } catch (Throwable e) { fail(e); } finally { inUse.set(i, 0); } })) inUse.set(i, 0);
    }
    public void sound(byte[] data, int channels, long time) {
        work.post(() -> { try { if (alive()) addSound(data, channels, time); } catch (Throwable e) { fail(e); } });
    }
    public void stop() {
        if (stopping || work == null) return;
        stopping = true;
        work.post(() -> { try { if (alive()) { state = "saving"; close(); } } catch (Throwable e) { fail(e); } });
        thread.quitSafely();
    }
    /** After this the memory of the game is never touched again. */
    public void forget() {
        stop();
        synchronized (papers) { for (int i = 0; i < papers.length; i++) papers[i] = null; }
    }

    // ---------- on the thread of the recorder

    private boolean alive() { return !state.startsWith("failed") && !state.startsWith("done"); }

    private void open() throws Exception {
        ContentResolver files = app.getContentResolver();
        ContentValues v = new ContentValues();
        v.put(MediaStore.MediaColumns.DISPLAY_NAME, name + ".mp4");
        v.put(MediaStore.MediaColumns.MIME_TYPE, "video/mp4");
        v.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_MOVIES + "/" + ALBUM);
        v.put(MediaStore.MediaColumns.IS_PENDING, 1);
        place = files.insert(MediaStore.Video.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY), v);
        if (place == null) throw new IllegalStateException("the headset did not give a place for the video");
        handle = files.openFileDescriptor(place, "rw");
        file = new MediaMuxer(handle.getFileDescriptor(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);

        MediaFormat f = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, width, height);
        f.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatYUV420Flexible);
        f.setInteger(MediaFormat.KEY_BIT_RATE, bits);
        f.setInteger(MediaFormat.KEY_FRAME_RATE, fps);
        f.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1);
        f.setInteger(MediaFormat.KEY_COLOR_STANDARD, MediaFormat.COLOR_STANDARD_BT709);
        f.setInteger(MediaFormat.KEY_COLOR_RANGE, MediaFormat.COLOR_RANGE_LIMITED);
        f.setInteger(MediaFormat.KEY_COLOR_TRANSFER, MediaFormat.COLOR_TRANSFER_SDR_VIDEO);
        video = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC);
        video.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
        video.start();
    }

    private void addPicture(int i, long time) {
        int in = video.dequeueInputBuffer(WAIT);
        if (in < 0) { collect(video, true, false); return; } // the headset is busy: leave this picture out
        int capacity = video.getInputBuffer(in).capacity();
        Image image = video.getInputImage(in);
        if (image == null) throw new IllegalStateException("the headset cannot take these pictures");
        synchronized (papers) { if (papers[i] != null) copy(papers[i], image); }
        MediaFormat f = video.getInputFormat();
        int line = f.containsKey(MediaFormat.KEY_STRIDE) ? f.getInteger(MediaFormat.KEY_STRIDE) : width;
        int rows = f.containsKey(MediaFormat.KEY_SLICE_HEIGHT) ? f.getInteger(MediaFormat.KEY_SLICE_HEIGHT) : height;
        int size = Math.min(capacity, Math.max(line, width) * Math.max(rows, height) * 3 / 2);
        lastVideo = Math.max(time, lastVideo + 1);
        video.queueInputBuffer(in, 0, size, lastVideo, 0);
        pictures++;
        collect(video, true, false);
        // a game without any sound still gets its video
        if (!writing && soundTrack < 0 && pictures > fps * 2 && sound == null) begin();
    }

    /** Copies NV12 into whatever order the recorder of this headset wants. */
    private void copy(ByteBuffer from, Image to) {
        Image.Plane[] p = to.getPlanes();
        ByteBuffer y = p[0].getBuffer(), u = p[1].getBuffer(), v = p[2].getBuffer(), src = from.duplicate();
        int line = p[0].getRowStride();
        for (int r = 0; r < height; r++) { src.limit((r + 1) * width).position(r * width); y.position(r * line); y.put(src); }
        int half = height / 2, start = width * height, uLine = p[1].getRowStride(), vLine = p[2].getRowStride(), uStep = p[1].getPixelStride(), vStep = p[2].getPixelStride();
        byte[] row = new byte[width], one = new byte[width / 2];
        src = from.duplicate();
        for (int r = 0; r < half; r++) {
            src.position(start + r * width); src.get(row);
            put(row, 0, u, r * uLine, uStep, one);
            put(row, 1, v, r * vLine, vStep, one);
        }
    }
    private void put(byte[] row, int first, ByteBuffer to, int at, int step, byte[] one) {
        if (step == 1) { for (int x = 0; x < one.length; x++) one[x] = row[x * 2 + first]; to.position(at); to.put(one); return; }
        for (int x = 0; x < one.length; x++) to.put(at + x * step, row[x * 2 + first]);
    }

    private void addSound(byte[] data, int ch, long time) throws Exception {
        if (sound == null) {
            if (writing) return; // the file has already begun without sound
            channels = ch;
            MediaFormat f = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, rate, ch);
            f.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC);
            f.setInteger(MediaFormat.KEY_BIT_RATE, SOUND_BITS);
            f.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 32768);
            sound = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC);
            sound.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
            sound.start();
        }
        int done = 0;
        while (done < data.length) {
            int in = sound.dequeueInputBuffer(WAIT);
            if (in < 0) { collect(sound, false, false); continue; }
            ByteBuffer b = sound.getInputBuffer(in); b.clear();
            int n = Math.min(b.remaining(), data.length - done); b.put(data, done, n);
            long at = time + done * 1000000L / (rate * channels * 2L);
            sound.queueInputBuffer(in, 0, n, at, 0);
            done += n;
            collect(sound, false, false);
        }
    }

    /** Fetches finished pieces. At the end it waits for the very last one. */
    private void collect(MediaCodec from, boolean isVideo, boolean toTheEnd) {
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        long until = System.nanoTime() + 5000000000L;
        while (true) {
            int out = from.dequeueOutputBuffer(info, toTheEnd ? WAIT : 0);
            if (out == MediaCodec.INFO_TRY_AGAIN_LATER) { if (!toTheEnd || System.nanoTime() > until) return; continue; }
            if (out == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
                if (!writing) { if (isVideo) videoTrack = file.addTrack(from.getOutputFormat()); else soundTrack = file.addTrack(from.getOutputFormat()); if (videoTrack >= 0 && soundTrack >= 0) begin(); }
                continue;
            }
            if (out < 0) continue;
            ByteBuffer b = from.getOutputBuffer(out);
            if ((info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) == 0 && info.size > 0) {
                b.position(info.offset).limit(info.offset + info.size);
                if (writing) write(b, info, isVideo);
                else {
                    Piece q = new Piece(); q.isVideo = isVideo; q.data = ByteBuffer.allocateDirect(info.size); q.data.put(b); q.data.flip();
                    q.info = new MediaCodec.BufferInfo(); q.info.set(0, info.size, info.presentationTimeUs, info.flags); early.add(q);
                }
            }
            from.releaseOutputBuffer(out, false);
            if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) return;
        }
    }
    private void begin() {
        if (writing || videoTrack < 0) return;
        file.start(); writing = true;
        for (Piece q : early) write(q.data, q.info, q.isVideo);
        early.clear();
    }
    private void write(ByteBuffer b, MediaCodec.BufferInfo info, boolean isVideo) {
        int track = isVideo ? videoTrack : soundTrack; if (track < 0) return;
        if (!isVideo) { info.presentationTimeUs = Math.max(info.presentationTimeUs, lastSound + 1); lastSound = info.presentationTimeUs; }
        info.flags &= ~MediaCodec.BUFFER_FLAG_END_OF_STREAM;
        file.writeSampleData(track, b, info);
    }

    private void end(MediaCodec c, boolean isVideo, long time) {
        for (int i = 0; i < 100; i++) {
            int in = c.dequeueInputBuffer(WAIT); if (in < 0) { collect(c, isVideo, false); continue; }
            c.queueInputBuffer(in, 0, 0, time, MediaCodec.BUFFER_FLAG_END_OF_STREAM); break;
        }
        collect(c, isVideo, true);
    }
    private void close() throws Exception {
        if (pictures == 0) throw new IllegalStateException("there was no picture");
        end(video, true, lastVideo + 1);
        if (sound != null) end(sound, false, lastVideo + 1);
        if (!writing) begin();
        if (!writing) throw new IllegalStateException("the video was too short");
        file.stop(); file.release(); file = null;
        letGo();
        long seconds = check();
        ContentValues v = new ContentValues(); v.put(MediaStore.MediaColumns.IS_PENDING, 0);
        app.getContentResolver().update(place, v, null, null);
        state = "done: Movies/" + ALBUM + ", " + seconds / 60 + ":" + (seconds % 60 < 10 ? "0" : "") + seconds % 60;
    }
    /** Opens the finished file again. Only a file that has a picture and a length counts as saved. */
    private long check() throws Exception {
        MediaMetadataRetriever r = new MediaMetadataRetriever();
        try {
            r.setDataSource(app, place);
            String has = r.extractMetadata(MediaMetadataRetriever.METADATA_KEY_HAS_VIDEO), long_ = r.extractMetadata(MediaMetadataRetriever.METADATA_KEY_DURATION);
            if (!"yes".equals(has) || long_ == null || Long.parseLong(long_) <= 0) throw new IllegalStateException("the file is damaged");
            return Math.max(1, Math.round(Long.parseLong(long_) / 1000.0));
        } finally { r.release(); }
    }
    private void letGo() {
        try { if (video != null) { video.stop(); video.release(); } } catch (Exception ignored) { } video = null;
        try { if (sound != null) { sound.stop(); sound.release(); } } catch (Exception ignored) { } sound = null;
        try { if (file != null) file.release(); } catch (Exception ignored) { } file = null;
        try { if (handle != null) handle.close(); } catch (Exception ignored) { } handle = null;
    }
    private void fail(Throwable e) {
        if (!alive()) return;
        state = "failed: " + (e.getMessage() == null ? e.getClass().getSimpleName() : e.getMessage());
        android.util.Log.w("BaboonBelow", "video", e);
        letGo(); early.clear();
        if (place != null) try { app.getContentResolver().delete(place, null, null); } catch (Exception ignored) { }
    }
}
