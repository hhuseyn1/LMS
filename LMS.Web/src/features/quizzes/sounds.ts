import { language } from '@/i18n'
import { t } from '@/i18n'

let audio: AudioContext | null = null

/**
 * Browsers only allow sound after a user gesture. Call this from a click (the
 * "Enter fullscreen" button) so later warnings can play even while the tab is hidden.
 */
export function unlockAudio() {
  try {
    audio ??= new AudioContext()
    if (audio.state === 'suspended') void audio.resume()
  } catch {
    /* no Web Audio: speech still works */
  }
}

function tone(frequency: number, start: number, duration: number, volume = 0.25) {
  if (!audio) return
  const oscillator = audio.createOscillator()
  const gain = audio.createGain()
  oscillator.type = 'square'
  oscillator.frequency.value = frequency
  gain.gain.setValueAtTime(volume, audio.currentTime + start)
  gain.gain.exponentialRampToValueAtTime(0.0001, audio.currentTime + start + duration)
  oscillator.connect(gain).connect(audio.destination)
  oscillator.start(audio.currentTime + start)
  oscillator.stop(audio.currentTime + start + duration)
}

const VOICE_LANG: Record<string, string> = { en: 'en-US', az: 'az-AZ', ru: 'ru-RU' }

/** Alarm beeps followed by a spoken "Do not switch tabs". */
export function playExitWarning() {
  unlockAudio()
  tone(880, 0, 0.18)
  tone(660, 0.22, 0.18)
  tone(880, 0.44, 0.3)

  try {
    const synth = window.speechSynthesis
    if (!synth) return
    synth.cancel()
    const utterance = new SpeechSynthesisUtterance(t('Do not switch tabs. Stay on the quiz screen.'))
    utterance.lang = VOICE_LANG[language] ?? 'en-US'
    utterance.rate = 1
    utterance.volume = 1
    window.setTimeout(() => synth.speak(utterance), 700)
  } catch {
    /* speech is a nice-to-have */
  }
}

/** Short two-note chime for the teacher when a student is flagged. */
export function playTeacherAlert() {
  unlockAudio()
  tone(523, 0, 0.15, 0.15)
  tone(784, 0.16, 0.25, 0.15)
}
