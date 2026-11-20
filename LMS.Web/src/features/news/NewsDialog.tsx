import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { newsApi } from '@/api/content'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { FileInput } from '@/components/ui/FileInput'
import { Input, Select, Textarea } from '@/components/ui/controls'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { mediaUrl } from '@/lib/format'
import { NewsType } from '@/types/enums'
import type { News } from '@/types/models'
import { t } from '@/i18n'
import { MAX_LENGTH } from '@/lib/validation'

interface Values {
  title: string
  description: string
  type: string
  bannerUrl: string
}

const IMAGE_ACCEPT = '.jpg,.jpeg,.png,.webp'

interface NewsDialogProps {
  /** An item to edit, "new" to create, or null when closed. */
  target: News | 'new' | null
  onClose: () => void
}

export function NewsDialog({ target, onClose }: NewsDialogProps) {
  const news = target !== null && target !== 'new' ? target : null
  const open = target !== null
  const [bannerMode, setBannerMode] = useState<'link' | 'file'>('link')
  const [file, setFile] = useState<File | null>(null)
  const { register, handleSubmit, reset, watch, formState } = useForm<Values>({
    defaultValues: { title: '', description: '', type: String(NewsType.Public), bannerUrl: '' },
  })
  const { errors } = formState
  const bannerUrl = watch('bannerUrl')

  useEffect(() => {
    if (!open) return
    reset({
      title: news?.title ?? '',
      description: news?.description ?? '',
      type: String(news?.newsType ?? NewsType.Public),
      bannerUrl: news?.banner ?? '',
    })
    setBannerMode('link')
    setFile(null)
  }, [open, news, reset])

  const save = useAppMutation(
    async (values: Values) => {
      let banner: string | null = values.bannerUrl.trim() || null
      if (bannerMode === 'file' && file) banner = await newsApi.uploadBanner(file)
      const body = { title: values.title.trim(), description: values.description.trim(), banner, type: Number(values.type) as NewsType }
      return news ? newsApi.update(news.id, body) : newsApi.create(body)
    },
    { success: news ? t('News item updated.') : t('News item published.'), invalidate: [['news']], onSuccess: onClose },
  )

  return (
    <Dialog open={open} onClose={onClose} dismissible={!save.isPending} title={news ? t('Edit news item') : t('New news item')} size="lg">
      <DialogForm onSubmit={handleSubmit((values) => save.mutate(values))}>
        <DialogBody className="space-y-5">
          <Field label={t('Title')} required error={errors.title?.message}>
            <Input autoFocus autoComplete="off" maxLength={MAX_LENGTH.title} {...register('title', { validate: (value) => value.trim().length > 0 || t('Enter a title.') })} />
          </Field>

          <Field label={t('Audience')} required hint={t('Teacher items are visible to teachers only; public items also reach students.')}>
            <Select {...register('type')}>
              <option value={NewsType.Public}>{t('Public — students and teachers')}</option>
              <option value={NewsType.Teacher}>{t('Teachers only')}</option>
            </Select>
          </Field>

          <Field label={t('Text')} required error={errors.description?.message}>
            <Textarea rows={7} maxLength={MAX_LENGTH.newsDescription} {...register('description', { validate: (value) => value.trim().length > 0 || t('Write the news text.') })} />
          </Field>

          <div>
            <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
              <span className="text-[13px] font-medium text-ink">{t('Banner')}</span>
              <SegmentedControl
                label={t('Banner source')}
                value={bannerMode}
                onChange={setBannerMode}
                options={[
                  { value: 'link', label: t('Link') },
                  { value: 'file', label: t('Upload') },
                ]}
              />
            </div>
            {bannerMode === 'link' ? (
              <Field label={t('Banner URL')} hideLabel>
                <Input type="url" placeholder="https://…" maxLength={MAX_LENGTH.shortText} {...register('bannerUrl')} />
              </Field>
            ) : (
              <Field label={t('Banner image')} hideLabel>
                <FileInput file={file} onChange={setFile} accept={IMAGE_ACCEPT} maxBytes={LIMITS.maxPhotoBytes} placeholder={t('Choose a JPG, PNG or WebP image')} />
              </Field>
            )}
            {bannerMode === 'link' && bannerUrl && (
              <img src={mediaUrl(bannerUrl)} alt="" className="mt-3 max-h-40 rounded-md border border-line object-cover" onError={(event) => (event.currentTarget.style.display = 'none')} />
            )}
          </div>
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{news ? t('Save changes') : t('Publish')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
