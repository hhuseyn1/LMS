import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { marketplaceApi } from '@/api/marketplace'
import { Button } from '@/components/ui/Button'
import { Dialog, DialogBody, DialogFooter, DialogForm } from '@/components/ui/Dialog'
import { Field } from '@/components/ui/Field'
import { FileInput } from '@/components/ui/FileInput'
import { Checkbox, Input, Textarea } from '@/components/ui/controls'
import { SegmentedControl } from '@/components/ui/SegmentedControl'
import { useAppMutation } from '@/hooks/useAppMutation'
import { LIMITS } from '@/lib/config'
import { mediaUrl } from '@/lib/format'
import type { MarketItem } from '@/types/models'
import { t } from '@/i18n'
import { NumberInput } from '@/components/ui/NumberInput'
import { MAX_LENGTH, MAX_MONEY, numberRule, parseNumber, requiredText } from '@/lib/validation'

interface Values {
  name: string
  description: string
  imageUrl: string
  price: string
  stock: string
  isActive: boolean
}

const IMAGE_ACCEPT = '.jpg,.jpeg,.png,.webp'

interface MarketItemDialogProps {
  /** An item to edit, "new" to create, or null when closed. */
  target: MarketItem | 'new' | null
  onClose: () => void
}

export function MarketItemDialog({ target, onClose }: MarketItemDialogProps) {
  const item = target !== null && target !== 'new' ? target : null
  const open = target !== null
  const [imageMode, setImageMode] = useState<'link' | 'file'>('link')
  const [file, setFile] = useState<File | null>(null)
  const { register, handleSubmit, reset, watch, formState } = useForm<Values>({
    defaultValues: { name: '', description: '', imageUrl: '', price: '', stock: '', isActive: true },
  })
  const { errors } = formState
  const imageUrl = watch('imageUrl')

  useEffect(() => {
    if (!open) return
    reset({
      name: item?.name ?? '',
      description: item?.description ?? '',
      imageUrl: item?.imageUrl ?? '',
      price: item ? String(item.price) : '',
      stock: item?.stock != null ? String(item.stock) : '',
      isActive: item?.isActive ?? true,
    })
    setImageMode('link')
    setFile(null)
  }, [open, item, reset])

  const save = useAppMutation(
    async (values: Values) => {
      let image: string | null = values.imageUrl.trim() || null
      if (imageMode === 'file' && file) image = await marketplaceApi.uploadImage(file)
      const body = {
        name: values.name.trim(),
        description: values.description.trim() || null,
        imageUrl: image,
        price: parseNumber(values.price) as number,
        stock: parseNumber(values.stock),
        isActive: values.isActive,
      }
      return item ? marketplaceApi.updateItem(item.id, body) : marketplaceApi.createItem(body)
    },
    { success: item ? t('Item updated.') : t('Item created.'), invalidate: [['marketplace']], onSuccess: onClose },
  )

  return (
    <Dialog open={open} onClose={onClose} dismissible={!save.isPending} title={item ? t('Edit item') : t('New item')} size="lg">
      <DialogForm onSubmit={handleSubmit((values) => save.mutate(values))}>
        <DialogBody className="space-y-5">
          <Field label={t('Name')} required error={errors.name?.message}>
            <Input autoFocus autoComplete="off" maxLength={MAX_LENGTH.marketItemName} {...register('name', { validate: requiredText(t('Enter an item name.')) })} />
          </Field>

          <Field label={t('Description')} error={errors.description?.message}>
            <Textarea rows={3} maxLength={1000} {...register('description')} />
          </Field>

          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t('Price (coins)')} required error={errors.price?.message}>
              <NumberInput
                {...register('price', {
                  validate: numberRule({ required: true, min: 1, max: MAX_MONEY, requiredMessage: t('Enter a price above 0.'), rangeMessage: t('Enter a price from 1 to {{max}}.', { max: MAX_MONEY }) }),
                })}
              />
            </Field>
            <Field label={t('Stock')} hint={t('Leave empty for unlimited.')} error={errors.stock?.message}>
              <NumberInput {...register('stock', { validate: numberRule({ min: 0, max: MAX_MONEY, rangeMessage: t('Enter a stock from 0 to {{max}}.', { max: MAX_MONEY }) }) })} />
            </Field>
          </div>

          <div>
            <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
              <span className="text-[13px] font-medium text-ink">{t('Image')}</span>
              <SegmentedControl
                label={t('Image source')}
                value={imageMode}
                onChange={setImageMode}
                options={[
                  { value: 'link', label: t('Link') },
                  { value: 'file', label: t('Upload') },
                ]}
              />
            </div>
            {imageMode === 'link' ? (
              <Field label={t('Image URL')} hideLabel>
                <Input type="text" placeholder="https://…" maxLength={MAX_LENGTH.shortText} {...register('imageUrl')} />
              </Field>
            ) : (
              <Field label={t('Image file')} hideLabel>
                <FileInput file={file} onChange={setFile} accept={IMAGE_ACCEPT} maxBytes={LIMITS.maxPhotoBytes} placeholder={t('Choose a JPG, PNG or WebP image')} />
              </Field>
            )}
            {imageMode === 'link' && imageUrl && (
              <img src={mediaUrl(imageUrl)} alt="" className="mt-3 max-h-40 rounded-md border border-line object-cover" onError={(event) => (event.currentTarget.style.display = 'none')} />
            )}
          </div>

          <Checkbox label={t('Visible in the shop')} description={t('Hidden items can’t be bought but keep their order history.')} {...register('isActive')} />
        </DialogBody>
        <DialogFooter>
          <Button onClick={onClose} disabled={save.isPending}>{t('Cancel')}</Button>
          <Button type="submit" variant="primary" loading={save.isPending}>{item ? t('Save changes') : t('Create item')}</Button>
        </DialogFooter>
      </DialogForm>
    </Dialog>
  )
}
