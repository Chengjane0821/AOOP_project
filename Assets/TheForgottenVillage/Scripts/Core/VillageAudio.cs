using UnityEngine;

namespace ForgottenVillage {
    [DisallowMultipleComponent]
    public class VillageAudio : MonoBehaviour {
        public AudioSource effects, ambient;
        public AudioClip laboratoryMusic;
        public AudioClip dreamMusic, engine;
        public AudioClip villageMusic, wind, roomTone;
        public AudioClip door;
        public AudioClip greeting;
        public AudioClip positive, negative;
        public AudioClip crash;
        public AudioClip woodTap;
        public AudioClip powerUp;
        public AudioClip scan;
        public AudioClip clue;
        public AudioClip labReader;
        public AudioClip ending;
        public AudioClip clickAsset, successAsset;
        AudioSource music;

        void Awake() {
            effects = Prepare(effects, .45f, false);
            ambient = Prepare(ambient, .12f, true);
            music = Prepare(null, .11f, true);
        }

        AudioSource Prepare(AudioSource source, float volume, bool loop) {
            if (!source) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.dopplerLevel = 0;
            source.loop = loop;
            source.volume = volume;
            return source;
        }

        static void Loop(AudioSource source, AudioClip clip) {
            if (source.clip == clip && (!clip || source.isPlaying)) return;
            source.Stop();
            source.clip = clip;
            if (clip) source.Play();
        }

        public void Play(AudioClip clip, float volume = 1f) {
            if (effects && clip) effects.PlayOneShot(clip, volume);
        }

        void Start() => SetRoom(-1);

        public void FlightMotor(bool flying) => Loop(ambient, flying ? engine : roomTone);

        public void EnterDream() => Loop(music, dreamMusic);

        public void EnterBedroom() {
            Loop(ambient, null);
            Loop(music, null);
        }

        public void SetRoom(int house) {
            Loop(ambient, house < 0 ? wind : roomTone);
            Loop(music, house < 0 ? villageMusic : house == 5 ? laboratoryMusic : null);
        }

        public void Click() => Play(clickAsset);
        public void Success() => Play(successAsset);
    }
}
