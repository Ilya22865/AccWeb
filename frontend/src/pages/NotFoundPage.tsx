import { Link } from 'react-router-dom'
import { Compass, Home, Search } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'

export function NotFoundPage() {
  return (
    <div className="container flex min-h-[70vh] items-center justify-center py-12">
      <Card className="w-full max-w-lg text-center" padding="lg">
        <div className="mx-auto mb-5 flex h-16 w-16 items-center justify-center rounded-2xl bg-[var(--accent-soft)] text-[var(--accent)]">
          <Compass className="h-8 w-8" />
        </div>
        <p className="font-display text-5xl font-bold text-[var(--accent)]">404</p>
        <h1 className="mt-3 text-xl font-bold">Страница не найдена</h1>
        <p className="mt-2 text-sm text-[var(--muted)]">
          Похоже, этот поворот уходит в никуда. Проверьте адрес или вернитесь на трассу.
        </p>
        <div className="mt-6 flex flex-col justify-center gap-2 sm:flex-row">
          <Link to="/">
            <Button className="w-full sm:w-auto">
              <Home className="h-4 w-4" /> На главную
            </Button>
          </Link>
          <Link to="/races">
            <Button variant="secondary" className="w-full sm:w-auto">
              <Search className="h-4 w-4" /> К гонкам
            </Button>
          </Link>
        </div>
      </Card>
    </div>
  )
}
