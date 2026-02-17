import { DataSource } from 'typeorm';
import { typeOrmConfig } from '../../config/typeorm.config';
import { seedLevelConfigs } from './level-configs.seed';
import { seedRemoteConfig } from './remote-config.seed';

async function runSeed() {
  console.log('🌱 Starting database seeding...\n');

  const dataSource = new DataSource(typeOrmConfig());

  try {
    await dataSource.initialize();
    console.log('✅ Database connection established\n');

    await seedLevelConfigs(dataSource);
    await seedRemoteConfig(dataSource);

    console.log('\n🎉 All seeds completed successfully!');
  } catch (error) {
    console.error('❌ Error during seeding:', error);
    process.exit(1);
  } finally {
    await dataSource.destroy();
  }
}

runSeed();
